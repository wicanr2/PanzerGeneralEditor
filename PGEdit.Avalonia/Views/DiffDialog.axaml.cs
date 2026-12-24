using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Interactivity;
using PGEdit.Avalonia.Models;

namespace PGEdit.Avalonia.Views;

public partial class DiffDialog : Window
{
    public DiffDialog()
    {
        InitializeComponent();
        Title = Ui.Text["DiffTitle"];
        Heading.Text = Ui.Text["DiffHeading"];
        Hint.Text = Ui.Text["DiffHint"];
        Apply.Content = Ui.Text["Confirm"];
    }

    public static IReadOnlyList<DiffRow> BuildDiff(UnitDto before, UnitDto after)
    {
        var rows = new List<DiffRow>();
        void Add<T>(string field, T b, T a)
        {
            if (!EqualityComparer<T>.Default.Equals(b, a))
                rows.Add(new DiffRow(field, b?.ToString() ?? "", a?.ToString() ?? ""));
        }
        Add(Ui.Text[nameof(UnitDto.Name)], before.Name, after.Name);
        Add(Ui.Text[nameof(UnitDto.SoftAttack)], before.SoftAttack, after.SoftAttack);
        Add(Ui.Text[nameof(UnitDto.HardAttack)], before.HardAttack, after.HardAttack);
        Add(Ui.Text[nameof(UnitDto.AirAttack)], before.AirAttack, after.AirAttack);
        Add(Ui.Text[nameof(UnitDto.NavalAttack)], before.NavalAttack, after.NavalAttack);
        Add(Ui.Text[nameof(UnitDto.GroundDefense)], before.GroundDefense, after.GroundDefense);
        Add(Ui.Text[nameof(UnitDto.AirDefense)], before.AirDefense, after.AirDefense);
        Add(Ui.Text[nameof(UnitDto.CloseDefense)], before.CloseDefense, after.CloseDefense);
        Add(Ui.Text[nameof(UnitDto.Initiative)], before.Initiative, after.Initiative);
        Add(Ui.Text[nameof(UnitDto.Range)], before.Range, after.Range);
        Add(Ui.Text[nameof(UnitDto.Spotting)], before.Spotting, after.Spotting);
        Add(Ui.Text[nameof(UnitDto.Movement)], before.Movement, after.Movement);
        Add(Ui.Text[nameof(UnitDto.Fuel)], before.Fuel, after.Fuel);
        Add(Ui.Text[nameof(UnitDto.Ammunition)], before.Ammunition, after.Ammunition);
        Add(Ui.Text[nameof(UnitDto.Cost)], before.Cost, after.Cost);
        Add(Ui.Text[nameof(UnitDto.LevelPression)], before.LevelPression, after.LevelPression);
        Add(Ui.Text[nameof(UnitDto.InitForce)], before.InitForce, after.InitForce);
        return rows;
    }

    public bool Confirmed { get; private set; }

    public void Load(IReadOnlyList<DiffRow> rows)
    {
        var list = this.FindControl<ItemsControl>("DiffList");
        if (list is not null) list.ItemsSource = rows;
    }

    public void Preview(IReadOnlyList<DiffRow> rows, int units, string warning)
    {
        Load(rows);
        Title = Ui.Text["PreviewBook"];
        Heading.Text = Ui.Format("PreviewCount", units, rows.Count);
        Hint.Text = warning + Ui.Text["PreviewHint"];
        Apply.Content = Ui.Text["ApplyBook"];
    }

    private void OnConfirm(object? sender, RoutedEventArgs e)
    {
        Confirmed = true;
        Close();
    }

    private void OnCancel(object? sender, RoutedEventArgs e)
    {
        Confirmed = false;
        Close();
    }
}
