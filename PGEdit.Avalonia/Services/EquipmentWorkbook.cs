using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using ClosedXML.Excel;
using PGEQReader;

namespace PGEdit.Avalonia.Services;

public static class EquipmentWorkbook
{
    private const string Schema = "PGEdit/2";
    private static string Key(int id) => "PG-" + id.ToString("000", Invariant);
    private const string Sheet = "Equipment";
    private const int Limit = 8 * 1024 * 1024;
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    internal static readonly string[] Fields = {
        "Name", "SoftAttack", "HardAttack", "AirAttack", "NavalAttack", "GroundDefense",
        "AirDefense", "CloseDefense", "Initiative", "Range", "Spotting", "Movement",
        "Fuel", "Ammunition", "Cost", "LevelPression", "InitForce"
    };

    public static byte[] Export(string[][] rows, string hash, int codePage, EquipmentText labels)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet(Sheet);
        var meta = book.AddWorksheet("PGEdit");
        meta.Cell("A1").Value = Schema;
        meta.Cell("A2").Value = hash;
        meta.Cell("A3").Value = codePage;
        meta.Cell("A4").Value = labels.Language;
        meta.Hide();
        int width = Fields.Length + 2;
        sheet.Cell(1, width).Value = labels["CheckKey"];
        sheet.Cell(1, 1).Value = "ID";
        for (int i = 0; i < Fields.Length; i++)
            sheet.Cell(1, i + 2).Value = labels[Fields[i]];
        for (int r = 0; r < rows.Length; r++)
        {
            sheet.Cell(r + 2, 1).Value = r;
            sheet.Cell(r + 2, width).Value = Key(r);
            // Treat names as literal text, including numeric names and leading '='.
            var name = rows[r][0];
            sheet.Cell(r + 2, 2).Value = name.StartsWith('\'') ? "'" + name : name;
            for (int c = 1; c < Fields.Length; c++)
                sheet.Cell(r + 2, c + 2).Value = int.Parse(rows[r][c], Invariant);
        }
        sheet.Columns(1, width).Width = 23;
        sheet.Column(1).Width = 10;
        sheet.Column(2).Width = 28;
        sheet.Row(1).Height = 30;
        var data = sheet.Range(1, 1, rows.Length + 1, width);
        data.SetAutoFilter();
        sheet.SheetView.Freeze(1, 2);
        var ids = sheet.Range(2, 1, rows.Length + 1, 1);
        sheet.Range(2, width, rows.Length + 1, width).Style.Fill.BackgroundColor = XLColor.FromHtml("#E0EBF8");
        ids.Style.NumberFormat.Format = "000";
        ids.Style.Fill.BackgroundColor = XLColor.FromHtml("#E0EBF8");
        sheet.Range(2, 2, rows.Length + 1, 2).Style.NumberFormat.Format = "@";
        var header = sheet.Range(1, 1, 1, width);
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#174778");
        header.Style.Font.FontColor = XLColor.White;
        header.Style.Font.Bold = true;
        header.Style.Alignment.WrapText = true;
        using var output = new MemoryStream();
        book.SaveAs(output);
        return output.ToArray();
    }

    private static void Require(bool condition)
    {
        if (!condition) throw new InvalidDataException(Ui.Text["WorkbookInvalid"]);
    }

    private static void CheckCell(bool valid, IXLCell cell, string key = "WorkbookInvalid")
    {
        if (!valid) throw new InvalidDataException($"{cell.Worksheet.Name}!{cell.Address} · {Ui.Text[key]}");
    }

    private static int Integer(IXLCell cell)
    {
        CheckCell(cell.DataType == XLDataType.Number, cell);
        var number = cell.GetDouble();
        CheckCell(number >= 0 && number <= int.MaxValue && number == Math.Truncate(number), cell);
        return (int)number;
    }

    // Read only literal values from an exported template. Never evaluate workbook formulas.
    public static string[][] Import(Stream input, string hash, int codePage, int count, int[]? excelRows = null)
    {
        using var copy = new MemoryStream();
        var buffer = new byte[65536];
        int read;
        while ((read = input.Read(buffer)) > 0)
        {
            Require(copy.Length + read <= Limit);
            copy.Write(buffer, 0, read);
        }
        copy.Position = 0;
        using (var zip = new ZipArchive(copy, ZipArchiveMode.Read, true))
        {
            Require(zip.Entries.Count <= 128 && zip.Entries.Sum(e => e.Length) <= 4L * Limit);
            Require(!zip.Entries.Any(e => e.FullName.EndsWith(".bin", StringComparison.OrdinalIgnoreCase)
                || e.FullName.StartsWith("xl/externalLinks/", StringComparison.OrdinalIgnoreCase)));
        }
        copy.Position = 0;
        using var book = new XLWorkbook(copy);
        Require(book.Worksheets.Count == 2 && book.Worksheets.Contains(Sheet) && book.Worksheets.Contains("PGEdit"));
        var meta = book.Worksheet("PGEdit");
        var sheet = book.Worksheet(Sheet);
        foreach (var page in book.Worksheets)
            foreach (var cell in page.CellsUsed())
                CheckCell(!cell.HasFormula, cell);
        var version = meta.Cell("A1").GetString();
        bool legacy = version == "PGEdit/1";
        Require(legacy || version == Schema);
        if (meta.Cell("A2").GetString() != hash || Integer(meta.Cell("A3")) != codePage)
            throw new InvalidDataException(Ui.Text["WorkbookSource"]);
        var tag = meta.Cell("A4").GetString();
        var labels = new EquipmentText(tag);
        Require(labels.Language == tag);
        CheckCell(sheet.Cell(1, 1).GetString() == "ID", sheet.Cell(1, 1));
        int width = Fields.Length + (legacy ? 1 : 2);
        int last = sheet.LastRowUsed()!.RowNumber();
        CheckCell(last == count + 1, sheet.Cell(Math.Min(last, count + 1) + 1, 1));
        CheckCell(sheet.LastColumnUsed()!.ColumnNumber() <= width, sheet.Cell(1, width + 1));
        if (!legacy) CheckCell(sheet.Cell(1, width).GetString() == labels["CheckKey"], sheet.Cell(1, width));
        for (int i = 0; i < Fields.Length; i++)
            CheckCell(sheet.Cell(1, i + 2).GetString() == labels[Fields[i]], sheet.Cell(1, i + 2));
        var rows = new string[count][];
        for (int r = 2; r <= count + 1; r++)
        {
            int id = Integer(sheet.Cell(r, 1));
            CheckCell(id < count && rows[id] == null, sheet.Cell(r, 1), "BadID");
            CheckCell(legacy ? id == r - 2 : sheet.Cell(r, width).GetString() == Key(id),
                sheet.Cell(r, 1), "RowMismatch");
            if (excelRows != null) excelRows[id] = r;
            var name = sheet.Cell(r, 2);
            CheckCell(name.DataType is XLDataType.Text or XLDataType.Blank, name);
            var row = rows[id] = new string[Fields.Length];
            row[0] = name.GetString();
            for (int i = 1; i < Fields.Length; i++)
                row[i] = Integer(sheet.Cell(r, i + 2)).ToString(Invariant);
        }
        return rows;
    }
}
