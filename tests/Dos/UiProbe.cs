using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using PGEdit.Avalonia;
using PGEdit.Avalonia.ViewModels;
using PGEdit.Avalonia.Views;

static class UiProbe
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
    static void Pump() => Dispatcher.UIThread.RunJobs();
    public static void Run(byte[][] inputs)
    {
        var dir = Directory.CreateTempSubdirectory("PG-UI-");
        Environment.SetEnvironmentVariable("PGEDIT_SETTINGS_DIR", dir.FullName);
        try
        {
            var lifetime = new ClassicDesktopStyleApplicationLifetime();
            AppBuilder.Configure<App>().UseSkia().WithInterFont()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .SetupWithLifetime(lifetime);
            var window = (MainWindow)lifetime.MainWindow!;
            var vm = (MainWindowViewModel)window.DataContext!;
            window.Show();
            Pump();
            var picker = window.FindControl<ComboBox>("LanguagePicker")!;
            for (int n = 0; n < inputs.Length; n++)
            {
                byte[] src = inputs[n];
                var path = Path.Combine(dir.FullName, $"sample{n}.eqp");
                File.WriteAllBytes(path, src);
                picker.SelectedIndex = 2;
                vm.EncodingIndex = 2;
                vm.LoadFile(path);
                Pump();
                Require(vm.Units.Count == 424 && vm.ActiveEncoding.Contains("850"), "Load DOS CP850");
                vm.SearchQuery = "GB Archer";
                Pump();
                vm.SelectedUnit = vm.FilteredUnits.Single();
                Pump();
                int offset = 52 + 50 * vm.Editor.Index + 21;
                Require(vm.Editor.Name == "GB Archer" && vm.Editor.SoftAttack == src[offset], "GB Archer");
                var edited = (byte[])src.Clone();
                edited[offset] ^= 1;
                vm.Editor.SoftAttack = edited[offset];
                foreach (int language in new[] { 0, 1, 3, 4, 2 })
                {
                    picker.SelectedIndex = language;
                    Pump();
                    using var frame = window.CaptureRenderedFrame();
                    Require(frame != null && vm.LanguageIndex == language && vm.ActiveEncoding.Contains("850")
                        && vm.Editor.IsDirty && vm.Editor.SoftAttack == edited[offset]
                        && vm.Editor.Name == "GB Archer" && File.ReadAllBytes(path).SequenceEqual(src), "Language change");
                }
                var (index, title, button, tag) = n == 0
                    ? (3, "确认更改", "确认保存", "zh-CN")
                    : (4, "変更の確認", "保存する", "ja");
                picker.SelectedIndex = index;
                Pump();
                var task = vm.SaveCommand.ExecuteAsync(null);
                Pump();
                var dlg = window.OwnedWindows.OfType<DiffDialog>().Single();
                Require(dlg.Title == title, tag + " dialog");
                var confirm = dlg.GetVisualDescendants().OfType<Button>()
                    .Single(b => Equals(b.Content, button));
                confirm.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump();
                Require(task.IsCompletedSuccessfully && File.ReadAllBytes(path).SequenceEqual(edited), "Save");
                string bak = Directory.GetFiles(dir.FullName, Path.GetFileName(path) + ".*.bak").Single();
                Require(File.ReadAllBytes(bak).SequenceEqual(src), "Backup");
                vm.UndoCommand.Execute(null);
                Require(File.ReadAllBytes(path).SequenceEqual(src), "Undo");
                vm.RedoCommand.Execute(null);
                Require(File.ReadAllBytes(path).SequenceEqual(edited), "Redo");
                vm.UndoCommand.Execute(null);
                Require(File.ReadAllBytes(path).SequenceEqual(src), "Final undo");
                var openSheet = vm.SheetCommand.ExecuteAsync(null);
                Pump();
                var sheet = window.OwnedWindows.OfType<SheetWindow>().Single();
                var workbook = sheet.ExportWorkbook();
                using var excel = new ClosedXML.Excel.XLWorkbook(new MemoryStream(workbook));
                var page = excel.Worksheet("Equipment");
                Require(page.LastRowUsed()!.RowNumber() == 425, "424 workbook rows");
                byte[] expected = (byte[])src.Clone();
                for (int i = 0; i < 424; i++)
                {
                    expected[52 + i * 50 + 37] ^= 1;
                    page.Cell(i + 2, 14).Value = expected[52 + i * 50 + 37];
                }
                using var output = new MemoryStream();
                excel.SaveAs(output);
                output.Position = 0;
                var preview = sheet.ImportWorkbook(output);
                Pump();
                Require(File.ReadAllBytes(path).SequenceEqual(src), "XLSX import wrote before review");
                void Click(Window w, string caption)
                {
                    w.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, caption))
                        .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Pump();
                }
                Click(sheet.OwnedWindows.OfType<DiffDialog>().Single(), new PGEQReader.EquipmentText(tag)["ApplyBook"]);
                Require(preview.IsCompletedSuccessfully && File.ReadAllBytes(path).SequenceEqual(src), "preview staging");
                Click(sheet, new PGEQReader.EquipmentText(tag)["Save"]);
                Click(sheet.OwnedWindows.OfType<DiffDialog>().Single(), button);
                Require(openSheet.IsCompletedSuccessfully && File.ReadAllBytes(path).SequenceEqual(expected), "XLSX save 424 units");
                vm.UndoCommand.Execute(null);
                Require(File.ReadAllBytes(path).SequenceEqual(src), "XLSX undo 424 units");
                Console.WriteLine($"PASS sample {n + 1} XLSX 424 units export, edit, import, review, save and undo");
                Console.WriteLine($"PASS sample {n + 1} headless zh-TW/en/zh-CN/ja/it CP850, {tag} save GB Archer {src[offset]} -> {edited[offset]} at {offset}, backup, undo, redo, undo");
            }
            window.Close();
        }
        finally { dir.Delete(true); }
    }
}
