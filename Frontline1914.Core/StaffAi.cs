namespace Frontline1914.Core;

/// <summary>
/// Heuristic opponent, "the other staff". Purchases, marches toward weak or
/// valuable fronts, and attacks when the odds look good. Every action goes
/// through <see cref="GameEngine"/> so illegal moves cannot slip through.
/// </summary>
public static class StaffAi
{
    public static void PlayTurn(GameEngine engine)
    {
        var guard = 0;
        while (engine.State.IsAiTurn && guard++ < 40)
        {
            switch (engine.State.Phase)
            {
                case GamePhase.Purchase:
                    Purchase(engine);
                    engine.EndPurchase();
                    break;
                case GamePhase.March:
                    March(engine);
                    engine.EndMarch();
                    break;
                case GamePhase.Battle:
                    Battle(engine);
                    engine.EndBattle();
                    break;
                case GamePhase.Supply:
                    engine.ConfirmSupply();
                    break;
                case GamePhase.Handoff:
                    engine.ConfirmHandoff();
                    break;
                default:
                    return;
            }
        }
    }

    public static void Purchase(GameEngine engine)
    {
        var state = engine.State;
        var side = state.ActiveSide;
        var safety = 0;
        while (state.SupplyOf(side) >= UnitStats.RifleCost && safety++ < 80)
        {
            var rifles = Count(state, side, UnitKind.RifleCorps);
            var batteries = Count(state, side, UnitKind.GunBattery);
            var wantBattery = state.SupplyOf(side) >= UnitStats.BatteryCost && batteries * 3 < rifles;
            var kind = wantBattery ? UnitKind.GunBattery : UnitKind.RifleCorps;
            if (state.SupplyOf(side) < UnitStats.Cost(kind))
            {
                kind = UnitKind.RifleCorps;
            }

            var place = ChoosePlacement(state, side);
            var result = engine.Buy(kind, place);
            if (!result.Ok)
            {
                break;
            }
        }
    }

    public static void March(GameEngine engine)
    {
        var state = engine.State;
        var side = state.ActiveSide;
        var moves = new List<(FrontId From, FrontId To, int Rifles, int Batteries)>();

        foreach (var front in state.Fronts)
        {
            var readyR = front.ReadyRifles(side);
            var readyB = front.ReadyBatteries(side);
            if (readyR + readyB == 0)
            {
                continue;
            }

            var dest = BestMarch(state, side, front.Id);
            if (dest is null || dest == front.Id)
            {
                continue;
            }

            var keep = MustHold(state, side, front.Id) ? 1 : 0;
            var sendR = readyR;
            var sendB = readyB;
            if (keep > 0 && sendR + sendB > keep)
            {
                if (sendR > 0) sendR--;
                else sendB--;
            }

            if (sendR + sendB <= 0)
            {
                continue;
            }

            var target = state.Front(dest.Value);
            var enemy = target.Stack(side.Opponent());
            if (!enemy.IsEmpty)
            {
                var attack = new UnitStack { Rifles = sendR, Batteries = sendB };
                if (!OddsLookGood(attack, enemy) && MapCatalog.Get(front.Id).IsCapital)
                {
                    continue;
                }

                if (!OddsLookGood(attack, enemy) && Combat.ExpectedHits(attack) * 1.15 < Combat.ExpectedHits(enemy))
                {
                    continue;
                }
            }

            moves.Add((front.Id, dest.Value, sendR, sendB));
        }

        foreach (var move in moves)
        {
            engine.March(move.From, move.To, move.Rifles, move.Batteries);
        }
    }

    public static void Battle(GameEngine engine)
    {
        var safety = 0;
        while (engine.ContestedFronts().Count > 0 && safety++ < 40)
        {
            var frontId = engine.ContestedFronts()[0];
            engine.SelectBattle(frontId);
            var rounds = 0;
            while (engine.State.Front(frontId).IsContested && rounds++ < 30)
            {
                var front = engine.State.Front(frontId);
                var atk = front.Stack(engine.State.ActiveSide);
                var def = front.Stack(engine.State.ActiveSide.Opponent());
                if (rounds > 1 &&
                    Combat.ExpectedHits(atk) * 1.4 < Combat.ExpectedHits(def) &&
                    engine.CanRetreat(front))
                {
                    engine.Retreat(frontId);
                    break;
                }

                var result = engine.FightRound(frontId);
                if (!result.Ok || result.BattleOver)
                {
                    break;
                }
            }

            if (engine.State.Front(frontId).IsContested)
            {
                if (engine.CanRetreat(engine.State.Front(frontId)))
                {
                    engine.Retreat(frontId);
                }
                else
                {
                    // Fight to a finish if retreat is impossible.
                    var finish = 0;
                    while (engine.State.Front(frontId).IsContested && finish++ < 40)
                    {
                        engine.FightRound(frontId);
                    }
                }
            }
        }
    }

    private static FrontId ChoosePlacement(GameState state, Side side)
    {
        var owned = state.Fronts.Where(f => f.Owner == side && !f.IsContested).ToList();
        var threatened = owned
            .Where(f => MapCatalog.Get(f.Id).Neighbors.Any(n => state.Front(n).HasUnits(side.Opponent())))
            .OrderByDescending(f => MapCatalog.Get(f.Id).IsCapital)
            .ThenBy(f => f.Stack(side).Total)
            .FirstOrDefault();
        if (threatened is not null)
        {
            return threatened.Id;
        }

        var capital = owned.FirstOrDefault(f => MapCatalog.Get(f.Id).IsCapital);
        return capital?.Id ?? owned[0].Id;
    }

    private static FrontId? BestMarch(GameState state, Side side, FrontId from)
    {
        FrontId? best = null;
        var bestScore = 0.5;
        foreach (var n in MapCatalog.Get(from).Neighbors)
        {
            var score = ScoreFront(state, side, n);
            if (score > bestScore)
            {
                bestScore = score;
                best = n;
            }
        }

        return best;
    }

    private static double ScoreFront(GameState state, Side side, FrontId id)
    {
        var def = MapCatalog.Get(id);
        var front = state.Front(id);
        var enemy = front.Stack(side.Opponent());
        var own = front.Stack(side);
        var value = def.SupplyIncome + (def.IsCapital ? 8 : 0);
        if (IsVictoryFront(state, side, id))
        {
            value += 20;
        }

        if (!enemy.IsEmpty)
        {
            var weakness = 6.0 / (1 + enemy.Total);
            return value * 0.4 + weakness * 6 - own.Total * 0.1;
        }

        if (front.Owner != side)
        {
            return value + 3;
        }

        var threatened = def.Neighbors.Any(n => state.Front(n).HasUnits(side.Opponent()));
        if (threatened && own.Total < 3)
        {
            return 4 + value * 0.2;
        }

        return 0;
    }

    private static bool IsVictoryFront(GameState state, Side side, FrontId id)
    {
        if (side == Side.Entente)
        {
            return id is FrontId.Berlin or FrontId.Vienna or FrontId.Constantinople;
        }

        return MapCatalog.EntenteCapitals.Contains(id);
    }

    private static bool MustHold(GameState state, Side side, FrontId id)
    {
        var def = MapCatalog.Get(id);
        if (def.IsCapital && state.Front(id).Owner == side)
        {
            return true;
        }

        return state.Front(id).Stack(side).Total <= 1;
    }

    private static bool OddsLookGood(UnitStack attack, UnitStack defence) =>
        Combat.ExpectedHits(attack) >= Combat.ExpectedHits(defence) * 0.85
        || attack.Total >= defence.Total + 2;

    private static int Count(GameState state, Side side, UnitKind kind) =>
        state.Fronts.Sum(f => f.Stack(side).Count(kind));
}
