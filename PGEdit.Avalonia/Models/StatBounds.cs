namespace PGEdit.Avalonia.Models;

/// <summary>
/// 各欄位的硬上限 (PANZEQUP.EQP byte ⇒ 0..255) 與「不破壞遊戲樂趣」的軟上限,
/// 來自原 PGEdit edit_init.cs create_object_message 的 tooltip 文字。
/// </summary>
public static class StatBounds
{
    public const int HardMaxByte = 255;
    public const int CostHardMax = 3060;          // 12 * 255
    public const int CostStep = 12;

    public static (int Soft, int Hard) Range(string field) => field switch
    {
        nameof(UnitDto.SoftAttack) => (25, 255),
        nameof(UnitDto.HardAttack) => (25, 255),
        nameof(UnitDto.AirAttack) => (25, 255),
        nameof(UnitDto.NavalAttack) => (25, 255),
        nameof(UnitDto.GroundDefense) => (25, 255),
        nameof(UnitDto.AirDefense) => (25, 255),
        nameof(UnitDto.CloseDefense) => (25, 255),
        nameof(UnitDto.Initiative) => (25, 255),
        nameof(UnitDto.Range) => (25, 255),
        nameof(UnitDto.Spotting) => (5, 255),
        nameof(UnitDto.Movement) => (10, 255),
        nameof(UnitDto.Fuel) => (255, 255),
        nameof(UnitDto.Ammunition) => (255, 255),
        nameof(UnitDto.LevelPression) => (50, 255),
        nameof(UnitDto.Cost) => (3060, 3060),
        _ => (255, 255),
    };

    public static string? Hint(string field) => field switch
    {
        nameof(UnitDto.SoftAttack) or nameof(UnitDto.HardAttack) or
        nameof(UnitDto.AirAttack) or nameof(UnitDto.NavalAttack) or
        nameof(UnitDto.GroundDefense) or nameof(UnitDto.AirDefense) or
        nameof(UnitDto.CloseDefense) or nameof(UnitDto.Range) or
        nameof(UnitDto.Spotting) or nameof(UnitDto.Movement)
            => Ui.Format("HintLimit", Ui.Text[field], Range(field).Soft),
        nameof(UnitDto.Initiative) or nameof(UnitDto.Fuel) or nameof(UnitDto.Ammunition) or
        nameof(UnitDto.Cost) or nameof(UnitDto.LevelPression) or nameof(UnitDto.Name)
            => Ui.Text["Hint" + field],
        _ => null,
    };
}
