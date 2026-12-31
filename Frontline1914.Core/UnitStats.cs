namespace Frontline1914.Core;

public static class UnitStats
{
    public const int RifleCost = 3;
    public const int BatteryCost = 4;
    public const int RifleHitMax = 2;
    public const int BatteryHitMax = 3;

    public static int Cost(UnitKind kind) => kind switch
    {
        UnitKind.RifleCorps => RifleCost,
        UnitKind.GunBattery => BatteryCost,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public static int HitMax(UnitKind kind) => kind switch
    {
        UnitKind.RifleCorps => RifleHitMax,
        UnitKind.GunBattery => BatteryHitMax,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public static bool IsHit(UnitKind kind, int d6) => d6 >= 1 && d6 <= HitMax(kind);

    public static string DisplayName(UnitKind kind) => kind switch
    {
        UnitKind.RifleCorps => "Rifle corps",
        UnitKind.GunBattery => "Gun battery",
        _ => kind.ToString()
    };
}

public static class SideInfo
{
    public static Side Opponent(this Side side) =>
        side == Side.Central ? Side.Entente : Side.Central;

    public static string DisplayName(this Side side) =>
        side == Side.Central ? "Central Powers" : "Entente";
}
