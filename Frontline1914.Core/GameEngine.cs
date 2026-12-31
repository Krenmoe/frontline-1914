namespace Frontline1914.Core;

public sealed class GameEngine
{
    private readonly IDice _dice;

    public GameState State { get; }

    public GameEngine(GameState state, IDice dice)
    {
        State = state;
        _dice = dice;
    }

    public static GameEngine NewCampaign(GameMode mode, Side humanSide, IDice dice)
    {
        var state = CreateStartingState(mode, humanSide);
        return new GameEngine(state, dice);
    }

    public static GameState CreateStartingState(GameMode mode, Side humanSide)
    {
        var state = new GameState
        {
            Mode = mode,
            HumanSide = humanSide,
            ActiveSide = Side.Central,
            Phase = GamePhase.Purchase,
            TurnNumber = 1,
            CentralSupply = MapCatalog.StartingIncome(Side.Central),
            EntenteSupply = MapCatalog.StartingIncome(Side.Entente)
        };

        foreach (var def in MapCatalog.Fronts)
        {
            var front = new FrontState
            {
                Id = def.Id,
                Owner = def.StartOwner
            };
            front.Stack(def.StartOwner).Rifles = def.StartRifles;
            front.Stack(def.StartOwner).Batteries = def.StartBatteries;
            state.Fronts.Add(front);
        }

        state.Log.Add("Campaign opens. Central Powers to purchase.");
        return state;
    }

    public ActionResult Buy(UnitKind kind, FrontId place)
    {
        if (State.Phase != GamePhase.Purchase)
        {
            return ActionResult.Fail("Purchase is closed.");
        }

        var cost = UnitStats.Cost(kind);
        if (State.SupplyOf(State.ActiveSide) < cost)
        {
            return ActionResult.Fail("Not enough supply.");
        }

        var front = State.Front(place);
        if (front.Owner != State.ActiveSide || front.IsContested)
        {
            return ActionResult.Fail("Place units on an owned, uncontested front.");
        }

        State.SetSupply(State.ActiveSide, State.SupplyOf(State.ActiveSide) - cost);
        front.Stack(State.ActiveSide).Add(kind, 1);
        var msg = $"{State.ActiveSide.DisplayName()} raised a {UnitStats.DisplayName(kind).ToLowerInvariant()} at {MapCatalog.Get(place).Name}.";
        State.Log.Add(msg);
        return ActionResult.Success(msg);
    }

    public ActionResult EndPurchase()
    {
        if (State.Phase != GamePhase.Purchase)
        {
            return ActionResult.Fail("Not in Purchase.");
        }

        BeginMarch();
        return ActionResult.Success("March phase.");
    }

    public ActionResult March(FrontId from, FrontId to, int rifles, int batteries)
    {
        if (State.Phase != GamePhase.March)
        {
            return ActionResult.Fail("March is closed.");
        }

        if (from == to)
        {
            return ActionResult.Fail("Choose a different front.");
        }

        if (!MapCatalog.AreAdjacent(from, to))
        {
            return ActionResult.Fail("Those fronts are not adjacent.");
        }

        if (rifles < 0 || batteries < 0 || rifles + batteries <= 0)
        {
            return ActionResult.Fail("March at least one unit.");
        }

        var side = State.ActiveSide;
        var src = State.Front(from);
        if (src.ReadyRifles(side) < rifles || src.ReadyBatteries(side) < batteries)
        {
            return ActionResult.Fail("Those units have already marched, or are not present.");
        }

        if (src.Stack(side).Rifles < rifles || src.Stack(side).Batteries < batteries)
        {
            return ActionResult.Fail("Not enough units on that front.");
        }

        src.Stack(side).Rifles -= rifles;
        src.Stack(side).Batteries -= batteries;
        src.SetReadyRifles(side, src.ReadyRifles(side) - rifles);
        src.SetReadyBatteries(side, src.ReadyBatteries(side) - batteries);

        var dst = State.Front(to);
        dst.Stack(side).Rifles += rifles;
        dst.Stack(side).Batteries += batteries;
        RecordOrigins(dst, side, from, rifles + batteries);

        var msg = $"{side.DisplayName()} marched {DescribeForce(rifles, batteries)} from {MapCatalog.Get(from).Name} to {MapCatalog.Get(to).Name}.";
        State.Log.Add(msg);
        return ActionResult.Success(msg);
    }

    public ActionResult EndMarch()
    {
        if (State.Phase != GamePhase.March)
        {
            return ActionResult.Fail("Not in March.");
        }

        OccupyUncontested();
        BeginBattle();
        return ActionResult.Success("Battle phase.");
    }

    public IReadOnlyList<FrontId> ContestedFronts() =>
        State.Fronts.Where(f => f.IsContested).Select(f => f.Id).ToList();

    public ActionResult SelectBattle(FrontId frontId)
    {
        if (State.Phase != GamePhase.Battle)
        {
            return ActionResult.Fail("Not in Battle.");
        }

        var front = State.Front(frontId);
        if (!front.IsContested)
        {
            return ActionResult.Fail("That front is not contested.");
        }

        State.ActiveCombat = new CombatSnapshot
        {
            Front = frontId,
            Round = 0
        };
        return ActionResult.Success($"Battle at {MapCatalog.Get(frontId).Name}.");
    }

    public CombatRoundResult FightRound(FrontId? frontId = null)
    {
        if (State.Phase != GamePhase.Battle)
        {
            return new CombatRoundResult { Ok = false, Message = "Not in Battle." };
        }

        var id = frontId ?? State.ActiveCombat?.Front;
        if (id is null)
        {
            return new CombatRoundResult { Ok = false, Message = "Select a contested front." };
        }

        if (State.ActiveCombat is null || State.ActiveCombat.Front != id || State.ActiveCombat.Resolved)
        {
            var selected = SelectBattle(id.Value);
            if (!selected.Ok)
            {
                return new CombatRoundResult { Ok = false, Message = selected.Message };
            }
        }

        var front = State.Front(id.Value);
        if (!front.IsContested)
        {
            return new CombatRoundResult { Ok = false, Message = "That front is not contested." };
        }

        var attacker = front.Stack(State.ActiveSide);
        var defender = front.Stack(State.ActiveSide.Opponent());
        var result = Combat.ResolveRound(attacker, defender, _dice);

        var combat = State.ActiveCombat!;
        combat.Round++;
        combat.LastAttackerHits = result.AttackerHits;
        combat.LastDefenderHits = result.DefenderHits;
        combat.LastAttackerRolls = result.AttackerRolls.ToList();
        combat.LastDefenderRolls = result.DefenderRolls.ToList();

        State.Log.Add(
            $"Round {combat.Round} at {MapCatalog.Get(front.Id).Name}: attack hits {result.AttackerHits}, defence hits {result.DefenderHits}.");

        if (result.BattleOver)
        {
            FinishBattle(front, retreated: false);
            return new CombatRoundResult
            {
                Ok = true,
                AttackerHits = result.AttackerHits,
                DefenderHits = result.DefenderHits,
                AttackerRolls = result.AttackerRolls,
                DefenderRolls = result.DefenderRolls,
                BattleOver = true,
                Outcome = combat.Outcome,
                Message = combat.Outcome
            };
        }

        return result;
    }

    public ActionResult Retreat(FrontId? frontId = null)
    {
        if (State.Phase != GamePhase.Battle)
        {
            return ActionResult.Fail("Not in Battle.");
        }

        var id = frontId ?? State.ActiveCombat?.Front;
        if (id is null)
        {
            return ActionResult.Fail("Select a contested front.");
        }

        var front = State.Front(id.Value);
        if (!front.IsContested)
        {
            return ActionResult.Fail("That front is not contested.");
        }

        if (!CanRetreat(front))
        {
            return ActionResult.Fail("No safe front to retreat to.");
        }

        ExecuteRetreat(front);
        FinishBattle(front, retreated: true);
        var msg = $"{State.ActiveSide.DisplayName()} retreated from {MapCatalog.Get(front.Id).Name}.";
        State.Log.Add(msg);
        return ActionResult.Success(msg);
    }

    public bool CanRetreat(FrontState front)
    {
        var side = State.ActiveSide;
        if (front.Stack(side).IsEmpty)
        {
            return false;
        }

        foreach (var origin in DistinctOrigins(front, side))
        {
            if (IsSafeRetreat(origin, side, front.Id))
            {
                return true;
            }
        }

        return MapCatalog.Get(front.Id).Neighbors.Any(n => IsSafeRetreat(n, side, front.Id));
    }

    public ActionResult EndBattle()
    {
        if (State.Phase != GamePhase.Battle)
        {
            return ActionResult.Fail("Not in Battle.");
        }

        if (ContestedFronts().Count > 0)
        {
            return ActionResult.Fail("Resolve every contested front first.");
        }

        CheckVictory();
        if (State.Phase == GamePhase.Victory)
        {
            return ActionResult.Success("Victory.");
        }

        BeginSupply();
        return ActionResult.Success("Supply phase.");
    }

    public ActionResult ConfirmSupply()
    {
        if (State.Phase != GamePhase.Supply)
        {
            return ActionResult.Fail("Not in Supply.");
        }

        CheckVictory();
        if (State.Phase == GamePhase.Victory)
        {
            return ActionResult.Success("Victory.");
        }

        var next = State.ActiveSide.Opponent();
        State.ActiveSide = next;
        if (next == Side.Central)
        {
            State.TurnNumber++;
        }

        if (State.Mode == GameMode.Hotseat)
        {
            State.Phase = GamePhase.Handoff;
            State.Log.Add($"Handoff: {next.DisplayName()} to take the phone.");
            return ActionResult.Success("Handoff.");
        }

        BeginPurchase();
        return ActionResult.Success($"{next.DisplayName()} to purchase.");
    }

    public ActionResult ConfirmHandoff()
    {
        if (State.Phase != GamePhase.Handoff)
        {
            return ActionResult.Fail("No handoff pending.");
        }

        BeginPurchase();
        return ActionResult.Success($"{State.ActiveSide.DisplayName()} to purchase.");
    }

    public void PlayAiTurnIfNeeded()
    {
        if (!State.IsAiTurn)
        {
            return;
        }

        StaffAi.PlayTurn(this);
    }

    public int IncomeOf(Side side) =>
        State.Fronts.Where(f => f.Owner == side && !f.IsContested)
            .Sum(f => MapCatalog.Get(f.Id).SupplyIncome);

    public bool Holds(Side side, FrontId id)
    {
        var front = State.Front(id);
        return front.Owner == side && !front.HasUnits(side.Opponent());
    }

    public Side? EvaluateVictory()
    {
        var ententeBerlin = Holds(Side.Entente, FrontId.Berlin);
        var ententeSecond = Holds(Side.Entente, FrontId.Vienna) || Holds(Side.Entente, FrontId.Constantinople);
        if (ententeBerlin && ententeSecond)
        {
            return Side.Entente;
        }

        var centralParisOrLondon = Holds(Side.Central, FrontId.Paris) || Holds(Side.Central, FrontId.London);
        var ententeCapitalsHeldByCentral = MapCatalog.EntenteCapitals.Count(c => Holds(Side.Central, c));
        if (centralParisOrLondon && ententeCapitalsHeldByCentral >= 2)
        {
            return Side.Central;
        }

        return null;
    }

    private void BeginPurchase()
    {
        State.Phase = GamePhase.Purchase;
        State.ActiveCombat = null;
        State.LastSupply = null;
        State.PendingBattles.Clear();
        State.Log.Add($"{State.ActiveSide.DisplayName()} Purchase, turn {State.TurnNumber}.");
    }

    private void BeginMarch()
    {
        State.Phase = GamePhase.March;
        foreach (var front in State.Fronts)
        {
            front.CentralReadyRifles = front.Central.Rifles;
            front.CentralReadyBatteries = front.Central.Batteries;
            front.EntenteReadyRifles = front.Entente.Rifles;
            front.EntenteReadyBatteries = front.Entente.Batteries;
            front.CentralOrigins.Clear();
            front.EntenteOrigins.Clear();
        }

        State.Log.Add($"{State.ActiveSide.DisplayName()} March.");
    }

    private void BeginBattle()
    {
        State.Phase = GamePhase.Battle;
        State.PendingBattles = ContestedFronts().ToList();
        State.ActiveCombat = State.PendingBattles.Count > 0
            ? new CombatSnapshot { Front = State.PendingBattles[0] }
            : null;
        State.Log.Add(State.PendingBattles.Count == 0
            ? "No battles this phase."
            : $"{State.PendingBattles.Count} contested front(s).");
    }

    private void BeginSupply()
    {
        State.Phase = GamePhase.Supply;
        var side = State.ActiveSide;
        var lines = new List<string>();
        var income = 0;
        foreach (var front in State.Fronts.Where(f => f.Owner == side))
        {
            var def = MapCatalog.Get(front.Id);
            if (front.IsContested)
            {
                lines.Add($"{def.Name}: contested, 0");
                continue;
            }

            income += def.SupplyIncome;
            lines.Add($"{def.Name}: +{def.SupplyIncome}");
        }

        State.SetSupply(side, State.SupplyOf(side) + income);
        State.LastSupply = new SupplySnapshot
        {
            Side = side,
            Income = income,
            TreasuryAfter = State.SupplyOf(side),
            Lines = lines
        };
        State.Log.Add($"{side.DisplayName()} collected {income} supply.");
    }

    private void OccupyUncontested()
    {
        foreach (var front in State.Fronts)
        {
            if (front.IsContested)
            {
                continue;
            }

            if (front.HasUnits(Side.Central) && !front.HasUnits(Side.Entente))
            {
                front.Owner = Side.Central;
            }
            else if (front.HasUnits(Side.Entente) && !front.HasUnits(Side.Central))
            {
                front.Owner = Side.Entente;
            }
        }
    }

    private void FinishBattle(FrontState front, bool retreated)
    {
        var attacker = State.ActiveSide;
        var defender = attacker.Opponent();
        var combat = State.ActiveCombat ?? new CombatSnapshot { Front = front.Id };

        if (!retreated && front.Stack(defender).IsEmpty && front.HasUnits(attacker))
        {
            front.Owner = attacker;
            combat.Outcome = $"{attacker.DisplayName()} holds {MapCatalog.Get(front.Id).Name}.";
        }
        else if (front.Stack(attacker).IsEmpty && front.HasUnits(defender))
        {
            front.Owner = defender;
            combat.Outcome = $"{defender.DisplayName()} holds {MapCatalog.Get(front.Id).Name}.";
        }
        else if (retreated)
        {
            front.Owner = defender;
            combat.Outcome = $"{attacker.DisplayName()} withdrew from {MapCatalog.Get(front.Id).Name}.";
        }
        else if (front.Stack(attacker).IsEmpty && front.Stack(defender).IsEmpty)
        {
            combat.Outcome = $"{MapCatalog.Get(front.Id).Name} is empty. Previous owner remains.";
        }

        combat.Resolved = true;
        State.ActiveCombat = combat;
        State.PendingBattles.Remove(front.Id);
        front.Origins(Side.Central).Clear();
        front.Origins(Side.Entente).Clear();
        State.Log.Add(combat.Outcome);

        var next = ContestedFronts().FirstOrDefault();
        if (ContestedFronts().Count > 0)
        {
            State.ActiveCombat = new CombatSnapshot { Front = next };
        }
    }

    private void ExecuteRetreat(FrontState front)
    {
        var side = State.ActiveSide;
        var stack = front.Stack(side);
        var rifles = stack.Rifles;
        var batteries = stack.Batteries;
        stack.Rifles = 0;
        stack.Batteries = 0;

        var fallback = ChooseRetreatFront(front, side);
        var dest = State.Front(fallback);
        dest.Stack(side).Rifles += rifles;
        dest.Stack(side).Batteries += batteries;
        if (dest.Owner != side && dest.Stack(side.Opponent()).IsEmpty)
        {
            dest.Owner = side;
        }
    }

    private FrontId ChooseRetreatFront(FrontState front, Side side)
    {
        foreach (var origin in DistinctOrigins(front, side))
        {
            if (IsSafeRetreat(origin, side, front.Id))
            {
                return origin;
            }
        }

        return MapCatalog.Get(front.Id).Neighbors.First(n => IsSafeRetreat(n, side, front.Id));
    }

    private bool IsSafeRetreat(FrontId id, Side side, FrontId from)
    {
        if (id == from)
        {
            return false;
        }

        var dest = State.Front(id);
        return dest.Stack(side.Opponent()).IsEmpty;
    }

    private static IEnumerable<FrontId> DistinctOrigins(FrontState front, Side side) =>
        front.Origins(side).Values.Distinct();

    private static void RecordOrigins(FrontState dest, Side side, FrontId from, int units)
    {
        var origins = dest.Origins(side);
        for (var i = 0; i < units; i++)
        {
            origins[$"{from}-{Guid.NewGuid():N}"] = from;
        }
    }

    private void CheckVictory()
    {
        var winner = EvaluateVictory();
        if (winner is null)
        {
            return;
        }

        State.Winner = winner;
        State.Phase = GamePhase.Victory;
        State.Log.Add($"{winner.Value.DisplayName()} wins the campaign.");
    }

    private static string DescribeForce(int rifles, int batteries)
    {
        var parts = new List<string>();
        if (rifles > 0) parts.Add($"{rifles} rifle corps");
        if (batteries > 0) parts.Add($"{batteries} gun batter{(batteries == 1 ? "y" : "ies")}");
        return string.Join(" and ", parts);
    }
}
