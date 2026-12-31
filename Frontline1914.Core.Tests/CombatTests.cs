using Frontline1914.Core;

namespace Frontline1914.Core.Tests;

public class CombatTests
{
    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(4, false)]
    [InlineData(5, false)]
    [InlineData(6, false)]
    public void Rifle_hits_on_1_or_2(int roll, bool hit)
    {
        Assert.Equal(hit, UnitStats.IsHit(UnitKind.RifleCorps, roll));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(5, false)]
    [InlineData(6, false)]
    public void Battery_hits_on_1_2_or_3(int roll, bool hit)
    {
        Assert.Equal(hit, UnitStats.IsHit(UnitKind.GunBattery, roll));
    }

    [Fact]
    public void RollStack_counts_rifle_and_battery_hits()
    {
        var stack = new UnitStack { Rifles = 2, Batteries = 2 };
        // rifles 2 (hit), 3 (miss); batteries 3 (hit), 4 (miss)
        var dice = new SequenceDice(2, 3, 3, 4);

        var (hits, rolls) = Combat.RollStack(stack, dice);

        Assert.Equal(2, hits);
        Assert.Equal(new[] { 2, 3, 3, 4 }, rolls);
    }

    [Fact]
    public void Casualties_come_off_rifles_first()
    {
        var stack = new UnitStack { Rifles = 2, Batteries = 2 };

        Combat.ApplyCasualties(stack, 3);

        Assert.Equal(0, stack.Rifles);
        Assert.Equal(1, stack.Batteries);
    }

    [Fact]
    public void Simultaneous_casualties_apply_after_both_sides_roll()
    {
        var attacker = new UnitStack { Rifles = 2, Batteries = 0 };
        var defender = new UnitStack { Rifles = 2, Batteries = 0 };
        // attacker rolls 1,2 both hit; defender rolls 1,6 one hit
        var dice = new SequenceDice(1, 2, 1, 6);

        var result = Combat.ResolveRound(attacker, defender, dice);

        Assert.Equal(2, result.AttackerHits);
        Assert.Equal(1, result.DefenderHits);
        Assert.Equal(1, attacker.Rifles);
        Assert.Equal(0, defender.Rifles);
        Assert.True(result.BattleOver);
    }

    [Fact]
    public void Both_sides_can_take_losses_in_the_same_round()
    {
        var attacker = new UnitStack { Rifles = 3, Batteries = 0 };
        var defender = new UnitStack { Rifles = 3, Batteries = 0 };
        var dice = new SequenceDice(1, 6, 6, 2, 2, 6);

        Combat.ResolveRound(attacker, defender, dice);

        Assert.Equal(1, attacker.Rifles);
        Assert.Equal(2, defender.Rifles);
    }
}
