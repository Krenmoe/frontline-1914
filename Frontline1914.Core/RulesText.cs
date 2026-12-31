namespace Frontline1914.Core;

/// <summary>Shared rules copy for the in-app rules screen.</summary>
public static class RulesText
{
    public const string Title = "Frontline 1914";

    public static IReadOnlyList<(string Heading, string Body)> Sections { get; } =
    [
        ("The campaign",
            "Frontline 1914 is an original two-staff campaign. The Central Powers and the Entente contest eighteen fronts. " +
            "Each staff takes a turn of four phases: Purchase, March, Battle, then Supply. The Central Powers open the campaign."),
        ("Fronts and capitals",
            "Central capitals: Berlin, Vienna, Constantinople. Entente capitals: Paris, London, Petrograd, Rome. " +
            "The other fronts are the Rhine, Silesia, Galicia, Courland, Belgium, the Channel, the Alps, the Balkans, the Adriatic, the Levant, and the North Sea."),
        ("Purchase",
            "Spend supply. A rifle corps costs 3. A gun battery costs 4. Place each new unit on a front you own that is not contested. Unspent supply stays in the treasury."),
        ("March",
            "Each rifle corps and gun battery may march once to an adjacent front. March into friendly, empty, or enemy fronts. Units that arrive cannot march again this phase."),
        ("Battle",
            "If both staffs have units on the same front, they fight. The staff whose turn it is attacks. Combat is simultaneous: both sides roll, then casualties apply. " +
            "Each rifle corps hits on 1–2 on a d6. Each gun battery hits on 1–3. Rounds repeat until one side is eliminated or the attacker retreats. " +
            "Casualties come off rifle corps first, then gun batteries. Retreat returns surviving attackers to the fronts they marched from, or to an adjacent friendly front if that origin is unsafe."),
        ("Supply",
            "Collect the printed supply of every front you own that is not contested. Then the other staff takes its turn."),
        ("Victory",
            "The Entente wins by holding Berlin plus Vienna or Constantinople. The Central Powers win by holding Paris or London plus one more Entente capital. " +
            "Holding a front means you own it and no enemy units remain there."),
        ("Pass the phone",
            "In two-player mode the board is hidden on a handoff screen between turns so the next staff cannot study the map until they take the phone."),
        ("The other staff",
            "In solo mode a heuristic staff plays the opposing side. It buys units, marches toward weak or valuable fronts, and attacks when the odds look favourable.")
    ];
}
