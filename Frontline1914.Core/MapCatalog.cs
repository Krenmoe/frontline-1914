namespace Frontline1914.Core;

public sealed class FrontDefinition
{
    public required FrontId Id { get; init; }
    public required string Name { get; init; }
    public required string ShortName { get; init; }
    public required bool IsCapital { get; init; }
    public required Side HomeSide { get; init; }
    public required int SupplyIncome { get; init; }
    public required Side StartOwner { get; init; }
    public required int StartRifles { get; init; }
    public required int StartBatteries { get; init; }
    public required FrontId[] Neighbors { get; init; }
    public required double MapX { get; init; }
    public required double MapY { get; init; }
}

/// <summary>
/// Original 18-front campaign map. Adjacency, ownership, garrisons, and supply
/// are documented in the in-app rules screen and the README.
/// </summary>
public static class MapCatalog
{
    public const int FrontCount = 18;

    public static readonly FrontId[] CentralCapitals =
    [
        FrontId.Berlin, FrontId.Vienna, FrontId.Constantinople
    ];

    public static readonly FrontId[] EntenteCapitals =
    [
        FrontId.Paris, FrontId.London, FrontId.Petrograd, FrontId.Rome
    ];

    public static IReadOnlyList<FrontDefinition> Fronts { get; } = Build();

    private static readonly Dictionary<FrontId, FrontDefinition> ById =
        Fronts.ToDictionary(f => f.Id);

    public static FrontDefinition Get(FrontId id) => ById[id];

    public static bool AreAdjacent(FrontId a, FrontId b) =>
        Get(a).Neighbors.Contains(b);

    public static IReadOnlyList<FrontId> CapitalsOf(Side side) =>
        side == Side.Central ? CentralCapitals : EntenteCapitals;

    public static int StartingIncome(Side side) =>
        Fronts.Where(f => f.StartOwner == side).Sum(f => f.SupplyIncome);

    private static List<FrontDefinition> Build() =>
    [
        F(FrontId.Berlin, "Berlin", "Berlin", true, Side.Central, 8, Side.Central, 5, 2,
            248, 148, FrontId.Rhine, FrontId.Silesia, FrontId.Courland, FrontId.NorthSea),
        F(FrontId.Vienna, "Vienna", "Vienna", true, Side.Central, 6, Side.Central, 4, 1,
            214, 268, FrontId.Silesia, FrontId.Galicia, FrontId.Alps, FrontId.Adriatic, FrontId.Balkans),
        F(FrontId.Constantinople, "Constantinople", "Constant.", true, Side.Central, 5, Side.Central, 3, 1,
            268, 404, FrontId.Balkans, FrontId.Adriatic, FrontId.Levant),
        F(FrontId.Paris, "Paris", "Paris", true, Side.Entente, 7, Side.Entente, 5, 2,
            92, 178, FrontId.Channel, FrontId.Belgium, FrontId.Rhine, FrontId.Alps),
        F(FrontId.London, "London", "London", true, Side.Entente, 7, Side.Entente, 4, 1,
            62, 68, FrontId.Channel, FrontId.NorthSea),
        F(FrontId.Petrograd, "Petrograd", "Petrograd", true, Side.Entente, 6, Side.Entente, 4, 1,
            318, 52, FrontId.Courland, FrontId.Galicia),
        F(FrontId.Rome, "Rome", "Rome", true, Side.Entente, 5, Side.Entente, 3, 1,
            118, 318, FrontId.Alps, FrontId.Adriatic),
        F(FrontId.Rhine, "the Rhine", "Rhine", false, Side.Central, 4, Side.Central, 4, 1,
            168, 176, FrontId.Paris, FrontId.Belgium, FrontId.Berlin, FrontId.Silesia),
        F(FrontId.Silesia, "Silesia", "Silesia", false, Side.Central, 3, Side.Central, 3, 1,
            248, 214, FrontId.Berlin, FrontId.Rhine, FrontId.Vienna, FrontId.Galicia, FrontId.Courland),
        F(FrontId.Galicia, "Galicia", "Galicia", false, Side.Central, 3, Side.Central, 3, 1,
            304, 248, FrontId.Silesia, FrontId.Courland, FrontId.Petrograd, FrontId.Vienna, FrontId.Balkans),
        F(FrontId.Courland, "Courland", "Courland", false, Side.Central, 2, Side.Central, 2, 1,
            268, 96, FrontId.Berlin, FrontId.Silesia, FrontId.Galicia, FrontId.Petrograd),
        F(FrontId.Belgium, "Belgium", "Belgium", false, Side.Central, 3, Side.Central, 3, 1,
            148, 112, FrontId.Channel, FrontId.Paris, FrontId.Rhine, FrontId.NorthSea),
        F(FrontId.Channel, "the Channel", "Channel", false, Side.Entente, 2, Side.Entente, 2, 0,
            88, 118, FrontId.London, FrontId.Paris, FrontId.Belgium, FrontId.NorthSea),
        F(FrontId.Alps, "the Alps", "Alps", false, Side.Entente, 3, Side.Entente, 2, 1,
            128, 242, FrontId.Paris, FrontId.Vienna, FrontId.Rome),
        F(FrontId.Balkans, "the Balkans", "Balkans", false, Side.Entente, 3, Side.Entente, 3, 1,
            268, 332, FrontId.Vienna, FrontId.Galicia, FrontId.Adriatic, FrontId.Constantinople),
        F(FrontId.Adriatic, "the Adriatic", "Adriatic", false, Side.Entente, 2, Side.Entente, 2, 0,
            176, 338, FrontId.Rome, FrontId.Vienna, FrontId.Balkans, FrontId.Constantinople, FrontId.Levant),
        F(FrontId.Levant, "the Levant", "Levant", false, Side.Central, 2, Side.Central, 2, 0,
            268, 468, FrontId.Constantinople, FrontId.Adriatic),
        F(FrontId.NorthSea, "the North Sea", "N. Sea", false, Side.Entente, 2, Side.Entente, 2, 0,
            168, 42, FrontId.London, FrontId.Berlin, FrontId.Belgium, FrontId.Channel)
    ];

    private static FrontDefinition F(
        FrontId id,
        string name,
        string shortName,
        bool capital,
        Side home,
        int income,
        Side owner,
        int rifles,
        int batteries,
        double x,
        double y,
        params FrontId[] neighbors) => new()
    {
        Id = id,
        Name = name,
        ShortName = shortName,
        IsCapital = capital,
        HomeSide = home,
        SupplyIncome = income,
        StartOwner = owner,
        StartRifles = rifles,
        StartBatteries = batteries,
        MapX = x,
        MapY = y,
        Neighbors = neighbors
    };
}
