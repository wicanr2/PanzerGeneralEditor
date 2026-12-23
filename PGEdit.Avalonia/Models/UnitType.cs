namespace PGEdit.Avalonia.Models;

/// <summary>
/// PANZEQUP.EQP byte offset 20 的 unit type (00–11).
/// 介面名稱使用共用資源，類別代碼不受語言影響。
/// </summary>
public enum UnitType : byte
{
    Infantry = 0x00,        // 步兵團
    Tank = 0x01,            // 戰車
    Recon = 0x02,           // 偵查車
    AntiTank = 0x03,        // 反戰車砲
    Artillery = 0x04,       // 砲兵
    AntiAircraft = 0x05,    // 防空砲 (自走)
    AirDefense = 0x06,      // 防空高射砲 (固定)
    Fort = 0x07,            // 碉堡
    Fighter = 0x08,         // 戰鬥機
    Bomber = 0x09,          // 轟炸機
    LevelBomber = 0x0A,     // 同溫層轟炸機
    Submarine = 0x0B,       // 潛水艇
    Destroyer = 0x0C,       // 驅逐艦
    Battleship = 0x0D,      // 主力艦
    Carrier = 0x0E,         // 航空母艦
    Truck = 0x0F,           // 裝甲車 / 卡車
    AirTransport = 0x10,    // 運輸機
    SeaTransport = 0x11,    // 運輸船
}

public enum MoveType : byte
{
    Tracked = 0,            // 履帶
    HalfTracked = 1,        // 半履帶
    Wheeled = 2,            // 輪胎
    Leg = 3,                // 徒步
    Towed = 4,              // 拖曳
    Air = 5,                // 飛行
    Sea = 6,                // 航行
    AllTerrain = 7,         // 全地形
}

public static class UnitTypeRegistry
{
    public static string DisplayName(UnitType t) => Ui.Text.TypeName((byte)t);
    public static string Glyph(UnitType t) => (byte)t <= 17 ? Ui.Text["Glyph" + (byte)t] : "?";
    public static string MoveTypeName(MoveType m) => Ui.Text.MoveName((byte)m);

    public static string Category(UnitType t) => t switch
    {
        UnitType.Infantry or UnitType.AntiTank or UnitType.Artillery or
        UnitType.AntiAircraft or UnitType.AirDefense or UnitType.Fort => Ui.Text["Land"],
        UnitType.Tank or UnitType.Recon or UnitType.Truck => Ui.Text["Armor"],
        UnitType.Fighter or UnitType.Bomber or UnitType.LevelBomber or
        UnitType.AirTransport => Ui.Text["Air"],
        UnitType.Submarine or UnitType.Destroyer or UnitType.Battleship or
        UnitType.Carrier or UnitType.SeaTransport => Ui.Text["Navy"],
        _ => Ui.Text["Other"],
    };
}
