using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PGEdit.Avalonia.Models;
using PGEdit.Avalonia.Services;
using PGEdit.Avalonia.Views;

namespace PGEdit.Avalonia.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly EquipmentFileService _file = new();
    private readonly BackupService _backup = new();
    private readonly UndoRedoService _history = new();

    public ObservableCollection<UnitListItemViewModel> Units { get; } = new();

    [ObservableProperty] private string? _filePath;
    [ObservableProperty] private string _searchQuery = string.Empty;
    [ObservableProperty] private UnitListItemViewModel? _selectedUnit;
    [ObservableProperty] private UnitEditorViewModel _editor = new();
    [ObservableProperty] private int _languageIndex = Array.IndexOf(Ui.Tags, Ui.Text.Language);
    [ObservableProperty] private int _encodingIndex;
    public string[] Languages { get; } = { "繁體中文", "English", "Italiano", "简体中文", "日本語" };
    public string[] Encodings { get; } = { "Big5 (CP950)", "DOS CP437", "DOS CP850", "Windows-1252" };
    private static readonly int[] CodePages = { 950, 437, 850, 1252 };
    private string _statusKey = "Ready";
    private object[] _statusArgs = Array.Empty<object>();
    private string? _backupName;
    public string StatusMessage => Ui.Format(_statusKey, _statusArgs);
    public string? BackupNotice => _backupName == null ? null : Ui.Format("Backup", _backupName);
    public string UnitCount => Ui.Format("Count", Units.Count);
    public string UnitNumber => Ui.Format("Unit", Editor.Index);
    public string FileLabel => FilePath ?? Ui.Text["NoFile"];
    public string ActiveEncoding => HasFile ? Ui.Format("CurrentEncoding", "CP" + _file.CodePage) : "";

    private void Status(string key, params object[] args)
    {
        _statusKey = key;
        _statusArgs = args;
        OnPropertyChanged(nameof(StatusMessage));
    }

    private void RefreshLabels()
    {
        OnPropertyChanged(nameof(BackupNotice));
        OnPropertyChanged(nameof(StatusMessage));
        OnPropertyChanged(nameof(UnitCount));
        OnPropertyChanged(nameof(UnitNumber));
        OnPropertyChanged(nameof(FileLabel));
        OnPropertyChanged(nameof(ActiveEncoding));
    }

    partial void OnLanguageIndexChanged(int value)
    {
        Ui.Apply(value, true);
        foreach (var item in Units) item.RefreshLanguage();
        Editor.RefreshLanguage();
        RefreshLabels();
    }

    public IEnumerable<UnitListItemViewModel> FilteredUnits =>
        string.IsNullOrWhiteSpace(SearchQuery)
            ? Units
            : Units.Where(u =>
                u.Name.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase)
                || Ui.Matches(u.Type, SearchQuery));

    public bool HasFile => !string.IsNullOrEmpty(FilePath);
    public bool CanSave => Editor.IsDirty && HasFile && SelectedUnit is not null;
    public bool CanUndo => _history.CanUndo;
    public bool CanRedo => _history.CanRedo;

    public MainWindowViewModel()
    {
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(CanSave)) SaveCommand.NotifyCanExecuteChanged();
            if (e.PropertyName == nameof(CanUndo)) UndoCommand.NotifyCanExecuteChanged();
            if (e.PropertyName == nameof(CanRedo)) RedoCommand.NotifyCanExecuteChanged();
        };
        Editor.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(UnitEditorViewModel.Name) && Editor.IsDirty) UpdateStatus();
            if (e.PropertyName == nameof(UnitEditorViewModel.IsDirty))
            {
                OnPropertyChanged(nameof(CanSave));
                UpdateStatus();
            }
        };
    }

    [RelayCommand]
    private async Task OpenAsync()
    {
        if (Editor.IsDirty && HasFile && Editor.ToDto() != _file.ReadOne(Editor.Index))
        {
            Status("UnsavedOpen");
            return;
        }
        var window = TopLevel();
        if (window is null) return;

        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = Ui.Text["Pick"],
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType(Ui.Text["Filter"])
                {
                    Patterns = new[] { "*.EQP", "*.eqp" },
                },
                FilePickerFileTypes.All,
            },
        });
        var picked = files.FirstOrDefault();
        if (picked?.Path.LocalPath is not { } path) return;

        LoadFile(path);
    }

    public void LoadFile(string path)
    {
        if ((uint)EncodingIndex >= CodePages.Length) return;
        IReadOnlyList<UnitDto> list;
        try { list = _file.Open(path, CodePages[EncodingIndex]); }
        catch (InvalidDataException) { Status("BadFormat"); return; }
        catch (DecoderFallbackException) { Status("BadEncoding", Encodings[EncodingIndex]); return; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Status("FileError");
            return;
        }
        _backupName = null;
        SearchQuery = string.Empty;
        FilePath = path;
        Units.Clear();
        foreach (var u in list)
        {
            Units.Add(new UnitListItemViewModel
            {
                Index = u.Index,
                Name = u.Name,
                Type = u.Type,
            });
        }
        OnPropertyChanged(nameof(FilteredUnits));
        OnPropertyChanged(nameof(HasFile));

        _backup.Reset();
        _history.Clear();
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));

        SelectedUnit = Units.FirstOrDefault();
        RefreshLabels();
        Status("Loaded", Units.Count, Path.GetFileName(path));
    }

    partial void OnSearchQueryChanged(string value) => OnPropertyChanged(nameof(FilteredUnits));

    partial void OnSelectedUnitChanged(UnitListItemViewModel? value)
    {
        OnPropertyChanged(nameof(CanSave));
        if (value is null) return;
        var dto = _file.ReadOne(value.Index);
        Editor.Load(dto);
        OnPropertyChanged(nameof(UnitNumber));
        OnPropertyChanged(nameof(CanSave));
        UpdateStatus();
    }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private async Task SaveAsync()
    {
        if (SelectedUnit is null || FilePath is null) return;

        var before = _file.ReadOne(Editor.Index);
        var after = Editor.ToDto();
        try { _file.ValidateName(after); }
        catch (EncoderFallbackException) { Status("BadName", "CP" + _file.CodePage); return; }

        IReadOnlyList<DiffRow> diff = DiffDialog.BuildDiff(before, after);
        if (diff.Count == 0)
        {
            Editor.Load(before);
            Status("NoChanges");
            return;
        }

        var owner = TopLevel() as Window;
        var dlg = new DiffDialog();
        dlg.Load(diff);
        if (owner is not null) await dlg.ShowDialog(owner);
        else dlg.Show();
        if (!dlg.Confirmed)
        {
            Status("Cancelled");
            return;
        }

        try
        {
            var bakPath = _backup.CreateIfFirstTime(FilePath);
            if (bakPath is not null)
            {
                _backupName = Path.GetFileName(bakPath);
                OnPropertyChanged(nameof(BackupNotice));
            }
            _file.WriteBack(after);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Status("FileError");
            return;
        }
        _history.Push(new UndoRedoService.Entry(Editor.Index, before, _file.ReadOne(after.Index)));
        RefreshAfterWrite(after.Index);
        Status("Saved", after.Index, after.Name);
    }

    [RelayCommand]
    private async Task SheetAsync()
    {
        if (FilePath is null || TopLevel() is not Window owner) return;
        if (Editor.IsDirty && Editor.ToDto() != _file.ReadOne(Editor.Index))
        {
            Status("SheetPending");
            return;
        }
        var dialog = new SheetWindow(_file, SelectedUnit?.Index ?? 0, changes =>
        {
            var before = changes.Select(u => _file.ReadOne(u.Index)).ToArray();
            var backup = _backup.CreateIfFirstTime(FilePath);
            if (backup != null)
            {
                _backupName = Path.GetFileName(backup);
                OnPropertyChanged(nameof(BackupNotice));
            }
            _file.WriteBatch(changes);
            _history.Push(new UndoRedoService.Entry(before, changes));
            foreach (var u in changes) RefreshAfterWrite(u.Index);
            OnPropertyChanged(nameof(FilteredUnits));
            Status("SheetSaved", changes.Length);
        });
        await dialog.ShowDialog(owner);
    }

    private void RefreshAfterWrite(int index)
    {
        var current = _file.ReadOne(index);
        Units[index].Name = current.Name;
        if (SelectedUnit?.Index == index) Editor.Load(current);
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        OnPropertyChanged(nameof(CanSave));
    }

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo() => Replay(true);

    [RelayCommand(CanExecute = nameof(CanRedo))]
    private void Redo() => Replay(false);

    private void Replay(bool undo)
    {
        var entry = undo ? _history.Undo() : _history.Redo();
        if (entry is null) return;
        try { _file.WriteBatch(undo ? entry.Before : entry.After); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            if (undo) _history.Redo(); else _history.Undo();
            Status("FileError");
            return;
        }
        foreach (var u in entry.Before) RefreshAfterWrite(u.Index);
        OnPropertyChanged(nameof(FilteredUnits));
        if (entry.Before.Length > 1)
        {
            Status(undo ? "BatchUndo" : "BatchRedo", entry.Before.Length);
            return;
        }
        Status(undo ? "Undone" : "Redone", entry.Index);
    }

    [RelayCommand]
    private void Prev()
    {
        if (Units.Count == 0 || SelectedUnit is null) return;
        var i = Units.IndexOf(SelectedUnit);
        SelectedUnit = Units[(i - 1 + Units.Count) % Units.Count];
    }

    [RelayCommand]
    private void Next()
    {
        if (Units.Count == 0 || SelectedUnit is null) return;
        var i = Units.IndexOf(SelectedUnit);
        SelectedUnit = Units[(i + 1) % Units.Count];
    }

    private void UpdateStatus()
    {
        if (!HasFile) return;
        Status(Editor.IsDirty ? "Modified" : "Selected", Editor.Index, Editor.Name);
    }

    private static TopLevel? TopLevel()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
            return d.MainWindow;
        return null;
    }
}
