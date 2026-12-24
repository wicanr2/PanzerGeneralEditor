using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using CommunityToolkit.Mvvm.ComponentModel;
using PGEdit.Avalonia.Models;
using PGEdit.Avalonia.Services;

namespace PGEdit.Avalonia.Views;

public sealed class SheetWindow : Window
{
    public sealed class Cell : ObservableObject
    {
        private string _value;
        public Cell(string value) => _value = value;
        public string Value { get => _value; set => SetProperty(ref _value, value ?? ""); }
    }

    private static readonly string[] Fields = {
        "Name", "SoftAttack", "HardAttack", "AirAttack", "NavalAttack", "GroundDefense",
        "AirDefense", "CloseDefense", "Initiative", "Range", "Spotting", "Movement",
        "Fuel", "Ammunition", "Cost", "LevelPression", "InitForce"
    };

    private static readonly System.Reflection.PropertyInfo[] Properties =
        Array.ConvertAll(Fields, field => typeof(UnitDto).GetProperty(field)!);

    public sealed class Row
    {
        public UnitDto Original { get; }
        public string Number => Original.Index.ToString("000");
        public Cell[] Cells { get; }
        private readonly string[] _initial;
        public bool Dirty => Cells.Where((c, i) => c.Value != _initial[i]).Any();

        public Row(UnitDto unit)
        {
            Original = unit;
            _initial = Properties.Select(p => p.GetValue(unit)!.ToString()!).ToArray();
            Cells = _initial.Select(s => new Cell(s)).ToArray();
        }
    }

    private readonly DataGrid _grid = new()
    {
        AutoGenerateColumns = false, CanUserSortColumns = false, CanUserReorderColumns = false,
        CanUserResizeColumns = true, SelectionMode = DataGridSelectionMode.Single,
        GridLinesVisibility = DataGridGridLinesVisibility.All, RowHeight = 34
    };
    private readonly TextBlock _status = new() { VerticalAlignment = VerticalAlignment.Center, TextWrapping = global::Avalonia.Media.TextWrapping.Wrap };
    private readonly Row[] _rows;
    private readonly EquipmentFileService _file;
    private readonly Action<UnitDto[]> _save;
    private bool _allowClose;
    private bool _busy;

    public SheetWindow(EquipmentFileService file, int selected, Action<UnitDto[]> save)
    {
        _file = file;
        _save = save;
        _rows = file.ReadAll().Select(u => new Row(u)).ToArray();
        Title = Ui.Text["Sheet"];
        Width = 1200;
        Height = 720;
        MinWidth = 740;
        MinHeight = 480;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        _grid.Columns.Add(new DataGridTextColumn { Header = "#", Binding = new Binding("Number"), IsReadOnly = true, Width = new DataGridLength(60) });
        for (int i = 0; i < Fields.Length; i++)
            _grid.Columns.Add(new DataGridTextColumn {
                Header = Ui.Text[Fields[i]], Width = new DataGridLength(i == 0 ? 192 : 148),
                Binding = new Binding($"Cells[{i}].Value", BindingMode.TwoWay)
            });
        _grid.FrozenColumnCount = 2;
        _grid.ItemsSource = _rows;
        _grid.CellEditEnded += (_, _) =>
            _status.Text = Ui.Format("Count", _rows.Length) + " · CP" + file.CodePage;
        _grid.SelectedIndex = selected;
        Opened += (_, _) => _grid.ScrollIntoView(_rows[selected], _grid.Columns[1]);
        _grid.AddHandler(KeyDownEvent, KeyPressed, RoutingStrategies.Tunnel);

        var review = new Button { Content = Ui.Text["Save"], Classes = { "primary" } };
        review.Click += async (_, _) => await Review();
        var discard = new Button { Content = Ui.Text["Discard"], Classes = { "ghost" } };
        discard.Click += (_, _) => { _allowClose = true; Close(); };
        var bar = new DockPanel { Margin = new Thickness(0, 12, 0, 0) };
        DockPanel.SetDock(review, Dock.Right);
        DockPanel.SetDock(discard, Dock.Right);
        discard.Margin = new Thickness(8, 0);
        bar.Children.Add(review);
        bar.Children.Add(discard);
        bar.Children.Add(_status);
        var root = new DockPanel { Margin = new Thickness(16) };
        var help = new TextBlock { Text = Ui.Text["SheetHelp"], TextWrapping = global::Avalonia.Media.TextWrapping.Wrap, Margin = new Thickness(0,0,0,12) };
        DockPanel.SetDock(help, Dock.Top);
        DockPanel.SetDock(bar, Dock.Bottom);
        root.Children.Add(help);
        root.Children.Add(bar);
        root.Children.Add(_grid);
        Content = root;
        _status.Text = Ui.Format("Count", _rows.Length) + " · CP" + file.CodePage;
        Closing += (_, e) =>
        {
            if (_allowClose) return;
            if (!_grid.CommitEdit() || _rows.Any(r => r.Dirty))
            {
                e.Cancel = true;
                _status.Text = Ui.Text["Save"] + " / " + Ui.Text["Discard"];
            }
        };
    }

    private async void KeyPressed(object? sender, KeyEventArgs e)
    {
        if (e.KeyModifiers != KeyModifiers.Control || e.Key is not (Key.V or Key.S)) return;
        e.Handled = true;
        if (_busy) return;
        if (e.Key == Key.S) { await Review(); return; }
        if (!_grid.CommitEdit()) return;
        int row = _grid.SelectedIndex, col = (_grid.CurrentColumn?.DisplayIndex ?? 0) - 1;
        if (Clipboard is not { } clipboard) return;
        try
        {
            _busy = true;
            var text = await clipboard.GetTextAsync();
            if (IsVisible && text != null) Paste(row, col, text);
        }
        catch (Exception) { _status.Text = Ui.Text["BadPaste"]; }
        finally { _busy = false; }
    }

    private string? Error(int row, int column, string value)
    {
        if (column == 0)
        {
            try { _file.ValidateName(_rows[row].Original with { Name = value }); }
            catch (EncoderFallbackException) { return $"#{row:000} " + Ui.Format("BadName", "CP" + _file.CodePage); }
            return null;
        }
        int max = StatBounds.Range(Fields[column]).Hard;
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) || number < 0 || number > max)
            return Ui.Format("BadCell", row, Ui.Text[Fields[column]], max);
        if (Fields[column] == "Cost" && number % 12 != 0) return $"#{row:000} " + Ui.Text["SheetHelp"];
        return null;
    }

    // Coordinates are zero based and exclude the read-only unit number.
    public bool Paste(int row, int col, string text)
    {
        var lines = text.ReplaceLineEndings("\n");
        if (lines.EndsWith('\n')) lines = lines[..^1];
        var cells = lines.Split('\n').Select(l => l.Split('\t')).ToArray();
        if (row < 0 || col < 0 || row > _rows.Length - cells.Length || col > Fields.Length - cells[0].Length ||
            cells.Any(l => l.Length != cells[0].Length))
        {
            _status.Text = Ui.Text["BadPaste"];
            return false;
        }
        for (int i = 0; i < cells.Length; i++)
            for (int j = 0; j < cells[i].Length; j++)
                if (Error(row + i, col + j, cells[i][j]) is { } error)
                {
                    _status.Text = error;
                    return false;
                }
        for (int i = 0; i < cells.Length; i++)
            for (int j = 0; j < cells[i].Length; j++)
                _rows[row + i].Cells[col + j].Value = cells[i][j];
        _status.Text = Ui.Text["Dirty"] + " · " + Ui.Format("Count", _rows.Count(r => r.Dirty));
        return true;
    }

    private async Task Review()
    {
        if (_busy || !_grid.CommitEdit()) return;
        var changes = new System.Collections.Generic.List<UnitDto>();
        var diff = new System.Collections.Generic.List<DiffRow>();
        foreach (var row in _rows.Where(r => r.Dirty))
        {
            var unit = row.Original with { Name = row.Cells[0].Value };
            for (int i = 0; i < Fields.Length; i++)
            {
                string value = row.Cells[i].Value;
                if (Error(unit.Index, i, value) is { } error)
                {
                    _status.Text = error;
                    _grid.ScrollIntoView(row, _grid.Columns[i + 1]);
                    return;
                }
                if (i > 0) Properties[i].SetValue(unit, int.Parse(value, CultureInfo.InvariantCulture));
            }
            if (unit == row.Original) continue;
            changes.Add(unit);
            diff.AddRange(DiffDialog.BuildDiff(row.Original, unit).Select(d => d with { Field = $"#{row.Number}  {d.Field}" }));
        }
        if (changes.Count == 0) { _status.Text = Ui.Text["NoChanges"]; return; }
        _busy = true;
        try
        {
            var dialog = new DiffDialog();
            dialog.Load(diff);
            await dialog.ShowDialog(this);
            if (!dialog.Confirmed) return;
            _save(changes.ToArray());
            _allowClose = true;
            Close();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _status.Text = Ui.Text["FileError"];
        }
        finally { _busy = false; }
    }
}
