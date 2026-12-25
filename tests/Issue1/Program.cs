using ClosedXML.Excel;
using Avalonia.Input;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using PGEdit.Avalonia;
using PGEdit.Avalonia.Models;
using PGEdit.Avalonia.Services;
using PGEdit.Avalonia.ViewModels;
using PGEdit.Avalonia.Views;
using PGEQReader;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
var temp = Directory.CreateTempSubdirectory("pgedit-").FullName;
Environment.SetEnvironmentVariable("PGEDIT_SETTINGS_DIR", temp);
string Local(string name) => Path.Combine(temp, name);
void Check(bool ok, string message)
{
    if (!ok) throw new Exception(message);
}
void Reject<T>(Action test) where T : Exception
{
    try { test(); }
    catch (T) { return; }
    throw new Exception("Expected " + typeof(T).Name);
}
byte[] Fixture(int count, byte[] name)
{
    var data = new byte[2 + count * 50];
    data[0] = (byte)count;
    data[1] = (byte)(count >> 8);
    "RESERVED"u8.CopyTo(data.AsSpan(2));
    name.CopyTo(data, 52);
    data[72] = 8;
    data[87] = 5;
    return data;
}
try
{
    var tags = new[] { "zh-TW", "en", "it", "zh-CN", "ja" };
    var rows = XDocument.Load("PGEQReader/Localization/Strings.xml").Root!.Elements().ToList();
    string Slots(string s) => string.Join(",", Regex.Matches(s, @"\{[^}]+\}").Select(m => m.Value).Order());
    foreach (var tag in tags)
    {
        var catalog = new EquipmentText(tag);
        Check(catalog.Language == tag, "catalog " + tag);
        foreach (var row in rows)
        {
            var key = row.Attribute("key")!.Value;
            Check(!string.IsNullOrWhiteSpace(row.Attribute(tag)?.Value) &&
                  Slots(catalog[key]) == Slots(row.Attribute("en")!.Value), tag + "/" + key);
        }
        Check(new pgeq_reader().get_type_name(8, catalog) == catalog["Type8"], tag);
        Check(catalog.MoveName(255) == catalog["Unknown"], "unknown move");
    }
    Check(new pgeq_reader().get_type_name(8) == "戰鬥機", "legacy reader");
    Check(new EquipmentText("xx")["Open"] == "Open…", "fallback");
    Console.WriteLine($"PASS {rows.Count} resource keys × {tags.Length}, placeholders and reader fallback");

    var service = new EquipmentFileService();
    foreach (var source in new[] { "PGCht/PANZEQUP.EQP", "PGCht/PANZEQUP.EQP-org", "PGEQConsole/PANZEQUP.EQP" })
    {
        string copy = Local("sample.eqp");
        File.Copy(source, copy, true);
        var original = File.ReadAllBytes(copy);
        var units = service.Open(copy);
        Check(units.Count == 437, "count");
        int full = 0, high = 0;
        foreach (var unit in units)
        {
            var raw = original.AsSpan(52 + unit.Index * 50, 20);
            if (!raw.Contains((byte)0)) full++;
            if (raw.IndexOfAnyInRange((byte)128, (byte)255) >= 0) high++;
            Check(Encoding.GetEncoding(950).GetBytes(unit.Name).AsSpan().SequenceEqual(raw.TrimEnd((byte)0)), "name");
            service.WriteBack(unit);
        }
        Check(File.ReadAllBytes(copy).SequenceEqual(original), "no-op changed bytes");
        foreach (var u in new[] { units[0], units[218], units[^1] })
        {
            service.WriteBack(u with { SoftAttack = u.SoftAttack ^ 1 });
            var expected = (byte[])original.Clone();
            expected[52 + 50 * u.Index + 21] ^= 1;
            Check(File.ReadAllBytes(copy).SequenceEqual(expected), "single byte delta");
            service.WriteBack(u);
            Check(File.ReadAllBytes(copy).SequenceEqual(original), "undo");
        }
        Console.WriteLine($"PASS {source} {original.Length} bytes, {units.Count} no-op, {high} non-ASCII, {full} full, 3 edits + restore");
    }

    var path = Local("generated.eqp");
    foreach (var (cp, label) in new[] { (950, "戰車"), (437, "Caffè"), (850, "Città ø"), (1252, "Unità €") })
    {
        var enc = Encoding.GetEncoding(cp);
        var data = Fixture(425, enc.GetBytes(label));
        data[71] = 0xA1; // padding after NUL
        File.WriteAllBytes(path, data);
        var units = service.Open(path, cp);
        var u = units[0];
        Check(units.Count == 424 && u.Name == label, "decode " + cp);
        service.WriteBack(u with { Fuel = 11 });
        data[52 + 37] = 11;
        Check(File.ReadAllBytes(path).SequenceEqual(data), "padding");
        var renamed = label + " 2";
        service.WriteBack(u with { Name = renamed });
        Check(service.Open(path, cp)[0].Name == renamed, "reopen " + cp);
        var snapshot = File.ReadAllBytes(path);
        foreach (string bad in new[] { "x\0y", "😀", new string('a', 20), new string('戰', 10) })
            Reject<EncoderFallbackException>(() => service.WriteBack(u with { Name = bad }));
        Check(File.ReadAllBytes(path).SequenceEqual(snapshot), "invalid name modified disk");
        Console.WriteLine($"PASS synthetic 425 records CP{cp}, rename/reopen, padding and invalid names");
    }
    var valid = Fixture(438, "12345678901234567890"u8.ToArray());
    File.WriteAllBytes(path, valid);
    var first = service.Open(path)[0];
    service.WriteBack(first with { Name = "1234567890123456789" });
    service.WriteBack(first);
    Check(File.ReadAllBytes(path).SequenceEqual(valid), "full label undo");
    var badHeader = (byte[])valid.Clone();
    badHeader[0]--;
    var badSlot = (byte[])valid.Clone();
    badSlot[2] = 0;
    string broken = Local("bad.eqp");
    foreach (var data in new[] { Array.Empty<byte>(), valid[..^1], valid[..^50], valid.Concat(new byte[1]).ToArray(),
                                 badHeader, badSlot, Fixture(501, new byte[0]) })
    {
        File.WriteAllBytes(broken, data);
        Reject<InvalidDataException>(() => service.Open(broken));
        Check(service.FilePath == path && service.ReadOne(0) == first, "failed open replaced document");
    }
    File.WriteAllBytes(broken, Fixture(2, new byte[] { 0xA4 }));
    Reject<DecoderFallbackException>(() => service.Open(broken));
    valid[73] ^= 1;
    File.WriteAllBytes(path, valid);
    Reject<IOException>(() => service.WriteBack(first));
    Check(File.ReadAllBytes(path).SequenceEqual(valid), "external change");
    Console.WriteLine("PASS invalid layout × 7, broken CP950, external change, full label undo");

    var history = new UndoRedoService();
    for (int i = 0; i < 101; i++) history.Push(new UndoRedoService.Entry(i, first, first));
    for (int i = 100; i > 0; i--) Check(history.Undo()?.Index == i, "history order");
    Check(!history.CanUndo && history.CanRedo, "history depth");
    Console.WriteLine("PASS history retains the latest 100 of 101 entries");

    Directory.CreateDirectory(Local("PGEdit.Avalonia"));
    File.WriteAllText(Local("PGEdit.Avalonia/language.txt"), "it");
    var lifetime = new ClassicDesktopStyleApplicationLifetime();
    AppBuilder.Configure<App>().UseSkia().WithInterFont()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
        .SetupWithLifetime(lifetime);
    var window = (MainWindow)lifetime.MainWindow!;
    var vm = (MainWindowViewModel)window.DataContext!;
    window.Width = 1100;
    window.Height = 700;
    window.Show();
    void Pump() => Dispatcher.UIThread.RunJobs();
    Pump();
    var picker = window.FindControl<ComboBox>("LanguagePicker")!;
    Check(picker.SelectedIndex == 2, "restore preference");
    var input = Fixture(3, "Falco"u8.ToArray());
    input[74] = 4;
    input[75] = 11;
    input[77] = 5;
    input[78] = 7;
    input[83] = 5;
    input[85] = 3;
    input[88] = 10;
    input[89] = 42;
    input[90] = 8;
    input[93] = 28;
    File.WriteAllBytes(path, input);
    vm.LoadFile(path);
    vm.SearchQuery = "Caccia";
    Pump();
    vm.SelectedUnit = vm.Units[0];
    vm.Editor.SoftAttack = 9;
    var selected = vm.SelectedUnit;
    foreach (int i in new[] { 0, 1, 3, 4, 2 })
    {
        picker.SelectedIndex = i;
        Pump();
        var text = new EquipmentText(tags[i]);
        Check(File.ReadAllText(Local("PGEdit.Avalonia/language.txt")) == tags[i], "remember " + tags[i]);
        using var frame = window.CaptureRenderedFrame();
        Check(frame != null, "headless render");
        Check(window.Title == text["Title"] && vm.LanguageIndex == i, "window " + window.Title);
        Check(vm.SelectedUnit == selected && vm.Editor.IsDirty && vm.Editor.SoftAttack == 9 &&
              vm.SearchQuery == "Caccia" && vm.FilteredUnits.Count() == 1, "lost edits");
        Check(vm.Editor.TypeName == text.TypeName(8) && vm.Editor.MoveTypeName == text.MoveName(5), "type");
        Check(vm.StatusMessage.Contains(text["Modified"].Split('·')[1]), "status");
        Check(File.ReadAllBytes(path).SequenceEqual(input) && vm.ActiveEncoding.Contains("950"), "switch wrote file");
        var diff = DiffDialog.BuildDiff(first, first with { SoftAttack = 9 });
        Check(diff.Single().Field == text["SoftAttack"], "diff");
        Check(window.GetVisualDescendants().OfType<Button>().Any(b => Equals(b.Content, text["Save"])), "save button");
        Console.WriteLine($"PASS headless {tags[i]} title, button, filter, status, dirty state, diff and file isolation");
    }
    Check(File.ReadAllText(Local("PGEdit.Avalonia/language.txt")) == "it", "preference");
    vm.EncodingIndex = 2;
    Check(vm.ActiveEncoding.Contains("950") && vm.SaveCommand.CanExecute(null), "current codec");
    var task = vm.SaveCommand.ExecuteAsync(null);
    Pump();
    if (task.IsFaulted) throw task.Exception!;
    var dlg = window.OwnedWindows.OfType<DiffDialog>().Single();
    Check(dlg.Title == "Verifica modifiche", "dialog");
    dlg.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, "Conferma salvataggio"))
       .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    Pump();
    Check(task.IsCompletedSuccessfully && vm.CanUndo && File.ReadAllBytes(path)[73] == 9, "save");
    Check(File.ReadAllBytes(Directory.GetFiles(temp, "*.bak").Single()).SequenceEqual(input), "backup");
    picker.SelectedIndex = 1;
    Pump();
    Check(vm.BackupNotice!.Contains("Backup created"), "backup language");
    vm.UndoCommand.Execute(null);
    Check(File.ReadAllBytes(path).SequenceEqual(input), "undo");
    vm.RedoCommand.Execute(null);
    Check(File.ReadAllBytes(path)[73] == 9, "redo");
    Console.WriteLine("PASS headless Italian confirmation, backup, switch, undo and redo");
    File.WriteAllBytes(broken, Fixture(2, Encoding.GetEncoding(850).GetBytes("Città ø")));
    vm.LoadFile(broken);
    Pump();
    Check(vm.ActiveEncoding.Contains("850") && vm.Editor.Name == "Città ø" && vm.Units.Count == 1 &&
          !vm.CanUndo && vm.BackupNotice == null, "reopen with the next encoding");
    Console.WriteLine("PASS reopen with a new path + CP850 and reset history");
    foreach (var language in Enumerable.Range(0, tags.Length))
    {
        picker.SelectedIndex = language;
        var labels = new EquipmentText(tags[language]);
        var sheetPath = Local("sheet-" + language + ".eqp");
        var source = File.ReadAllBytes("PGEQConsole/PANZEQUP.EQP");
        File.WriteAllBytes(sheetPath, source);
        vm.LoadFile(sheetPath);
        Pump();
        var opened = vm.SheetCommand.ExecuteAsync(null);
        Pump();
        if (opened.IsFaulted) throw opened.Exception!;
        var sheet = window.OwnedWindows.OfType<SheetWindow>().Single();
        var grid = sheet.GetVisualDescendants().OfType<DataGrid>().Single();
        Check(sheet.Title == labels["Sheet"] && grid.Columns.Count == 18, "localized sheet");
        using var rendered = sheet.CaptureRenderedFrame();
        Check(rendered != null && grid.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "BF109e"), "rendered grid");
        if (args.Length == 1)
        {
            Directory.CreateDirectory(args[0]);
            rendered!.Save(Path.Combine(args[0], "table-" + tags[language] + ".png"));
        }
        Check(!sheet.Paste(0, 1, "22\t2\n3\t256") && !sheet.Paste(436, 1, "3\n4")
            && !sheet.Paste(0, 14, "13") && !sheet.Paste(0, 0, "中")
            && !sheet.Paste(0, 1, "1\t2\n3"), "invalid clipboard");
        var gridRows = grid.ItemsSource!.Cast<SheetWindow.Row>().ToList();
        Check(gridRows.All(r => !r.Dirty), "no partial paste");
        foreach (var key in new[] { "ExportExcel", "ImportExcel" })
            Check(sheet.GetVisualDescendants().OfType<Button>().Any(b => Equals(b.Content, labels[key])), key);
        byte[] originalBook = sheet.ExportWorkbook();
        Check(sheet.ImportWorkbook(new MemoryStream(originalBook)).IsCompletedSuccessfully, "no preview if unchanged");
        Check(gridRows.All(r => !r.Dirty), "unchanged workbook");
        if (args.Length == 1) File.WriteAllBytes(Path.Combine(args[0], tags[language] + ".xlsx"), originalBook);
        byte[] Edited(Action<XLWorkbook> change)
        {
            using var book = new XLWorkbook(new MemoryStream(originalBook));
            var page = book.Worksheet("Equipment");
            Check(page.Cell("C1").GetString() == labels["SoftAttack"], "localized header");
            page.Cell("C2").Value = 17;
            page.Cell("D2").Value = 18;
            page.Cell("C3").Value = 19;
            page.Cell("D3").Value = 20;
            page.Cell("B3").Value = "Falco";
            change(book);
            using var output = new MemoryStream();
            book.SaveAs(output);
            return output.ToArray();
        }
        if (language == 0)
        {
            foreach (var invalid in new Action<XLWorkbook>[] {
                b => b.Worksheet("Equipment").Cell("A3").Value = 0,
                b => b.Worksheet("Equipment").Cell("A438").Value = 999,
                b => b.Worksheet("Equipment").Row(438).Delete(),
                b => b.Worksheet("Equipment").Cell("C1").Value = "Edited",
                b => b.Worksheet("Equipment").Cell("C438").Value = 256,
                b => b.Worksheet("Equipment").Cell("C438").Value = 0.5,
                b => b.Worksheet("Equipment").Cell("P438").Value = 13,
                b => b.Worksheet("Equipment").Cell("B438").Value = "中",
                b => b.Worksheet("Equipment").Cell("C438").FormulaA1 = "1+1",
                b => b.Worksheet("PGEdit").Cell("A2").Value = "wrong",
                b => b.Worksheet("PGEdit").Cell("A3").Value = 950
            })
            {
                var badBook = Edited(invalid);
                Reject<InvalidDataException>(() => sheet.ImportWorkbook(new MemoryStream(badBook)));
                Check(gridRows.All(r => !r.Dirty) && File.ReadAllBytes(sheetPath).SequenceEqual(source), "partial import");
            }
            Reject<InvalidDataException>(() => sheet.ImportWorkbook(new MemoryStream(new byte[16])));
            Console.WriteLine("PASS XLSX invalid IDs, missing rows, headers, bounds, encoding, cost, formulas, source and corrupt input");
        }
        var sorted = Edited(b =>
        {
            var page = b.Worksheet("Equipment");
            for (int col = 1; col <= 19; col++)
            {
                var a = page.Cell(2, col);
                var z = page.Cell(3, col);
                (a.Value, z.Value) = (z.Value, a.Value);
            }
        });
        void RejectAt(byte[] workbook, string address)
        {
            try { _ = sheet.ImportWorkbook(new MemoryStream(workbook)); }
            catch (InvalidDataException error)
            {
                Check(error.Message.Contains(address), $"expected {address}, got {error.Message}");
                Check(gridRows.All(r => !r.Dirty), "rejected workbook changed grid");
                return;
            }
            throw new Exception("Expected rejection at " + address);
        }
        if (language == 0)
        {
            RejectAt(Edited(b =>
            {
                b.Worksheet("Equipment").Cell("A2").Value = 1;
                b.Worksheet("Equipment").Cell("A3").Value = 0;
            }), "A2");
            RejectAt(Edited(b => b.Worksheet("Equipment").Cell("B2").Clear()), "B2");
            RejectAt(Edited(b => b.Worksheet("Equipment").Cell("B438").Value = "   "), "B438");
            RejectAt(Edited(b => b.Worksheet("Equipment").Cell("P438").Value = 13), "P438");
            using var badSorted = new XLWorkbook(new MemoryStream(sorted));
            badSorted.Worksheet("Equipment").Cell("C3").Value = 999;
            using var badStream = new MemoryStream();
            badSorted.SaveAs(badStream);
            RejectAt(badStream.ToArray(), "C3");
            var legacy = Edited(b =>
            {
                b.Worksheet("PGEdit").Cell("A1").Value = "PGEdit/1";
                b.Worksheet("Equipment").Column(19).Delete();
            });
            using var legacySorted = new XLWorkbook(new MemoryStream(legacy));
            legacySorted.Worksheet("Equipment").Cell("A2").Value = 1;
            legacySorted.Worksheet("Equipment").Cell("A3").Value = 0;
            using var legacyStream = new MemoryStream();
            legacySorted.SaveAs(legacyStream);
            RejectAt(legacyStream.ToArray(), "A2");
            var old = sheet.ImportWorkbook(new MemoryStream(legacy));
            Pump();
            ClickButton(sheet.OwnedWindows.OfType<DiffDialog>().Single(), labels["Cancel"]);
            Check(old.IsCompletedSuccessfully && gridRows.All(r => !r.Dirty), "legacy in-order preview");
            var permuted = Edited(b =>
            {
                var page = b.Worksheet("Equipment");
                (page.Cell("E2").Value, page.Cell("E8").Value) = (page.Cell("E8").Value, page.Cell("E2").Value);
            });
            var warning = sheet.ImportWorkbook(new MemoryStream(permuted));
            Pump();
            var alert = sheet.OwnedWindows.OfType<DiffDialog>().Single();
            Check(alert.FindControl<TextBlock>("Hint")!.Text!.Contains(labels["SortWarning"]), "permutation warning: " + alert.FindControl<TextBlock>("Hint")!.Text);
            ClickButton(alert, labels["Cancel"]);
            Check(warning.IsCompletedSuccessfully, "cancel permutation");
        }
        var preview = sheet.ImportWorkbook(new MemoryStream(sorted));
        Pump();
        var dialog = sheet.OwnedWindows.OfType<DiffDialog>().Single();
        Check(gridRows.All(r => !r.Dirty) && dialog.Title == labels["PreviewBook"], "preview before staging");
        Check(dialog.FindControl<TextBlock>("Heading")!.Text == string.Format(labels["PreviewCount"], 2, 5), "preview counts");
        ClickButton(dialog, labels["Cancel"]);
        Check(preview.IsCompletedSuccessfully && gridRows.All(r => !r.Dirty), "cancel import");
        var apply = sheet.ImportWorkbook(new MemoryStream(sorted));
        Pump();
        ClickButton(sheet.OwnedWindows.OfType<DiffDialog>().Single(), labels["ApplyBook"]);
        Check(apply.IsCompletedSuccessfully, "apply preview");
        Console.WriteLine($"PASS {tags[language]} row keys, preview count and cancel/apply");
        Check(gridRows[0].Cells[1].Value == "17" && gridRows[1].Cells[0].Value == "Falco", "sorted IDs");
        Reject<InvalidDataException>(() => sheet.ImportWorkbook(new MemoryStream(originalBook)));
        Check(File.ReadAllBytes(sheetPath).SequenceEqual(source), "import is staged");
        Console.WriteLine($"PASS {tags[language]} XLSX export, import, sorted IDs and pending edit guard");
        // Closing a modal dialog schedules focus restoration. Focus and settle the
        // grid before selecting a paste target, as a real cell click does.
        grid.Focus();
        Pump();
        grid.SelectedIndex = 0;
        grid.CurrentColumn = grid.Columns[2];
        Pump();
        Check(grid.SelectedIndex == 0 && grid.CurrentColumn == grid.Columns[2], "paste target");
        sheet.Clipboard!.SetTextAsync("21\t18\r\n19\t20\r\n").GetAwaiter().GetResult();
        grid.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.V, KeyModifiers = KeyModifiers.Control });
        var timeout = System.Diagnostics.Stopwatch.StartNew();
        do
        {
            Pump();
            if (gridRows[0].Cells[1].Value == "21") break;
            Thread.Sleep(5);
        } while (timeout.ElapsedMilliseconds < 3000);
        Check(gridRows[0].Cells[1].Value == "21" && gridRows[1].Cells[2].Value == "20",
            $"Ctrl+V {tags[language]} row={grid.SelectedIndex} column={grid.CurrentColumn?.DisplayIndex} value={gridRows[0].Cells[1].Value}");
        grid.SelectedIndex = 1;
        grid.CurrentColumn = grid.Columns[1];
        grid.Focus();
        Check(grid.BeginEdit(), "begin name edit");
        Pump();
        var nameBox = grid.GetVisualDescendants().OfType<TextBox>().Single(b => b.Text == "Falco");
        nameBox.Text = "Falco2";
        Pump();
        Check(grid.CommitEdit() && gridRows[1].Cells[0].Value == "Falco2", "commit name edit");
        void ClickButton(Window w, string label)
        {
            w.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, label))
                .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pump();
        }
        ClickButton(sheet, labels["Save"]);
        ClickButton(sheet.OwnedWindows.OfType<DiffDialog>().Single(), labels["Cancel"]);
        Check(File.ReadAllBytes(sheetPath).SequenceEqual(source) && gridRows[1].Dirty, "cancel review");
        ClickButton(sheet, labels["Save"]);
        ClickButton(sheet.OwnedWindows.OfType<DiffDialog>().Single(), labels["Confirm"]);
        byte[] changed = (byte[])source.Clone();
        changed[73] = 21; changed[74] = 18; changed[123] = 19; changed[124] = 20;
        Array.Clear(changed, 102, 20);
        "Falco2"u8.CopyTo(changed.AsSpan(102));
        Check(opened.IsCompletedSuccessfully && File.ReadAllBytes(sheetPath).SequenceEqual(changed), "batch bytes");
        Check(File.ReadAllBytes(Directory.GetFiles(temp, "sheet-" + language + ".eqp.*.bak").Single()).SequenceEqual(source), "batch backup");
        vm.UndoCommand.Execute(null);
        Check(!vm.CanUndo && File.ReadAllBytes(sheetPath).SequenceEqual(source), "batch undo");
        vm.RedoCommand.Execute(null);
        Check(File.ReadAllBytes(sheetPath).SequenceEqual(changed), "batch redo");
        Console.WriteLine($"PASS {tags[language]} grid, invalid ranges, Ctrl+V, cancel, save, backup, undo and redo");
    }
    if (args.Length == 1)
    {
        Directory.CreateDirectory(args[0]);
        string sample = Local("PANZEQUP.EQP");
        File.Copy("PGEQConsole/PANZEQUP.EQP", sample, true);
        vm.LoadFile(sample);
        vm.SelectedUnit = vm.Units.Single(u => u.Name == "ME262A1");
        foreach (int i in Enumerable.Range(0, tags.Length))
        {
            picker.SelectedIndex = i;
            Pump();
            using var frame = window.CaptureRenderedFrame();
            frame!.Save(Path.Combine(args[0], tags[i] + ".png"));
        }
    }
    window.Close();
}
finally { Directory.Delete(temp, true); }
