namespace Frontline1914.Core;

public sealed class UnitStack
{
    public int Rifles { get; set; }
    public int Batteries { get; set; }

    public int Total => Rifles + Batteries;

    public bool IsEmpty => Total == 0;

    public UnitStack Clone() => new() { Rifles = Rifles, Batteries = Batteries };

    public int Count(UnitKind kind) => kind == UnitKind.RifleCorps ? Rifles : Batteries;

    public void Add(UnitKind kind, int count)
    {
        if (kind == UnitKind.RifleCorps)
        {
            Rifles += count;
        }
        else
        {
            Batteries += count;
        }
    }

    public void Remove(UnitKind kind, int count)
    {
        if (kind == UnitKind.RifleCorps)
        {
            Rifles -= count;
        }
        else
        {
            Batteries -= count;
        }
    }
}

public sealed class FrontState
{
    public FrontId Id { get; set; }
    public Side Owner { get; set; }
    public UnitStack Central { get; set; } = new();
    public UnitStack Entente { get; set; } = new();

    /// <summary>Rifles that have not yet marched this March phase.</summary>
    public int CentralReadyRifles { get; set; }
    public int CentralReadyBatteries { get; set; }
    public int EntenteReadyRifles { get; set; }
    public int EntenteReadyBatteries { get; set; }

    /// <summary>Where attacking units marched from, used for retreat.</summary>
    public Dictionary<string, FrontId> CentralOrigins { get; set; } = new();
    public Dictionary<string, FrontId> EntenteOrigins { get; set; } = new();

    public UnitStack Stack(Side side) => side == Side.Central ? Central : Entente;

    public bool IsContested => !Central.IsEmpty && !Entente.IsEmpty;

    public bool HasUnits(Side side) => !Stack(side).IsEmpty;

    public int ReadyRifles(Side side) =>
        side == Side.Central ? CentralReadyRifles : EntenteReadyRifles;

    public int ReadyBatteries(Side side) =>
        side == Side.Central ? CentralReadyBatteries : EntenteReadyBatteries;

    public void SetReadyRifles(Side side, int value)
    {
        if (side == Side.Central) CentralReadyRifles = value;
        else EntenteReadyRifles = value;
    }

    public void SetReadyBatteries(Side side, int value)
    {
        if (side == Side.Central) CentralReadyBatteries = value;
        else EntenteReadyBatteries = value;
    }

    public Dictionary<string, FrontId> Origins(Side side) =>
        side == Side.Central ? CentralOrigins : EntenteOrigins;

    public FrontState Clone() => new()
    {
        Id = Id,
        Owner = Owner,
        Central = Central.Clone(),
        Entente = Entente.Clone(),
        CentralReadyRifles = CentralReadyRifles,
        CentralReadyBatteries = CentralReadyBatteries,
        EntenteReadyRifles = EntenteReadyRifles,
        EntenteReadyBatteries = EntenteReadyBatteries,
        CentralOrigins = new Dictionary<string, FrontId>(CentralOrigins),
        EntenteOrigins = new Dictionary<string, FrontId>(EntenteOrigins)
    };
}

public sealed class GameState
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    public GameMode Mode { get; set; }
    public Side HumanSide { get; set; }
    public Side ActiveSide { get; set; }
    public GamePhase Phase { get; set; }
    public int TurnNumber { get; set; }
    public int CentralSupply { get; set; }
    public int EntenteSupply { get; set; }
    public Side? Winner { get; set; }
    public List<FrontState> Fronts { get; set; } = [];
    public List<string> Log { get; set; } = [];
    public CombatSnapshot? ActiveCombat { get; set; }
    public SupplySnapshot? LastSupply { get; set; }
    public List<FrontId> PendingBattles { get; set; } = [];

    public int SupplyOf(Side side) => side == Side.Central ? CentralSupply : EntenteSupply;

    public void SetSupply(Side side, int value)
    {
        if (side == Side.Central) CentralSupply = value;
        else EntenteSupply = value;
    }

    public FrontState Front(FrontId id) => Fronts.First(f => f.Id == id);

    public bool IsAiTurn =>
        Mode == GameMode.Solo && ActiveSide != HumanSide && Phase != GamePhase.Victory;

    public GameState Clone() => new()
    {
        Version = Version,
        Mode = Mode,
        HumanSide = HumanSide,
        ActiveSide = ActiveSide,
        Phase = Phase,
        TurnNumber = TurnNumber,
        CentralSupply = CentralSupply,
        EntenteSupply = EntenteSupply,
        Winner = Winner,
        Fronts = Fronts.Select(f => f.Clone()).ToList(),
        Log = [.. Log],
        ActiveCombat = ActiveCombat?.Clone(),
        LastSupply = LastSupply?.Clone(),
        PendingBattles = [.. PendingBattles]
    };
}

public sealed class CombatSnapshot
{
    public FrontId Front { get; set; }
    public int Round { get; set; }
    public int LastAttackerHits { get; set; }
    public int LastDefenderHits { get; set; }
    public List<int> LastAttackerRolls { get; set; } = [];
    public List<int> LastDefenderRolls { get; set; } = [];
    public bool Resolved { get; set; }
    public string Outcome { get; set; } = "";

    public CombatSnapshot Clone() => new()
    {
        Front = Front,
        Round = Round,
        LastAttackerHits = LastAttackerHits,
        LastDefenderHits = LastDefenderHits,
        LastAttackerRolls = [.. LastAttackerRolls],
        LastDefenderRolls = [.. LastDefenderRolls],
        Resolved = Resolved,
        Outcome = Outcome
    };
}

public sealed class SupplySnapshot
{
    public Side Side { get; set; }
    public int Income { get; set; }
    public int TreasuryAfter { get; set; }
    public List<string> Lines { get; set; } = [];

    public SupplySnapshot Clone() => new()
    {
        Side = Side,
        Income = Income,
        TreasuryAfter = TreasuryAfter,
        Lines = [.. Lines]
    };
}

public sealed class ActionResult
{
    public bool Ok { get; init; }
    public string Message { get; init; } = "";

    public static ActionResult Success(string message = "") => new() { Ok = true, Message = message };
    public static ActionResult Fail(string message) => new() { Ok = false, Message = message };
}

public sealed class CombatRoundResult
{
    public bool Ok { get; init; }
    public string Message { get; init; } = "";
    public int AttackerHits { get; init; }
    public int DefenderHits { get; init; }
    public IReadOnlyList<int> AttackerRolls { get; init; } = [];
    public IReadOnlyList<int> DefenderRolls { get; init; } = [];
    public bool BattleOver { get; init; }
    public string Outcome { get; init; } = "";
}
