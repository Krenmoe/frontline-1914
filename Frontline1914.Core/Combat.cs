namespace Frontline1914.Core;

public static class Combat
{
    /// <summary>
    /// Roll one d6 per unit. Rifle corps hit on 1–2, gun batteries on 1–3.
    /// Roll order: rifles first, then batteries.
    /// </summary>
    public static (int Hits, List<int> Rolls) RollStack(UnitStack stack, IDice dice)
    {
        var rolls = new List<int>(stack.Total);
        var hits = 0;

        for (var i = 0; i < stack.Rifles; i++)
        {
            var roll = dice.RollD6();
            rolls.Add(roll);
            if (UnitStats.IsHit(UnitKind.RifleCorps, roll))
            {
                hits++;
            }
        }

        for (var i = 0; i < stack.Batteries; i++)
        {
            var roll = dice.RollD6();
            rolls.Add(roll);
            if (UnitStats.IsHit(UnitKind.GunBattery, roll))
            {
                hits++;
            }
        }

        return (hits, rolls);
    }

    /// <summary>
    /// Apply casualties. Rifle corps are removed first, then gun batteries.
    /// Hits beyond remaining units are ignored.
    /// </summary>
    public static void ApplyCasualties(UnitStack stack, int hits)
    {
        if (hits <= 0)
        {
            return;
        }

        var rifleLoss = Math.Min(stack.Rifles, hits);
        stack.Rifles -= rifleLoss;
        hits -= rifleLoss;
        stack.Batteries -= Math.Min(stack.Batteries, hits);
    }

    /// <summary>
    /// Simultaneous fire: both sides roll, then both take casualties.
    /// </summary>
    public static CombatRoundResult ResolveRound(UnitStack attacker, UnitStack defender, IDice dice)
    {
        var (atkHits, atkRolls) = RollStack(attacker, dice);
        var (defHits, defRolls) = RollStack(defender, dice);

        ApplyCasualties(defender, atkHits);
        ApplyCasualties(attacker, defHits);

        var over = attacker.IsEmpty || defender.IsEmpty;
        var outcome = "";
        if (attacker.IsEmpty && defender.IsEmpty)
        {
            outcome = "Both staffs are spent. The defender keeps the front.";
        }
        else if (defender.IsEmpty)
        {
            outcome = "The attack carries the front.";
        }
        else if (attacker.IsEmpty)
        {
            outcome = "The attack is broken.";
        }

        return new CombatRoundResult
        {
            Ok = true,
            AttackerHits = atkHits,
            DefenderHits = defHits,
            AttackerRolls = atkRolls,
            DefenderRolls = defRolls,
            BattleOver = over,
            Outcome = outcome,
            Message = over ? outcome : "Both sides fired. Casualties applied."
        };
    }

    public static double ExpectedHits(UnitStack stack) =>
        stack.Rifles * (UnitStats.RifleHitMax / 6.0) +
        stack.Batteries * (UnitStats.BatteryHitMax / 6.0);
}
