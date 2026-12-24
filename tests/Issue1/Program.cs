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
