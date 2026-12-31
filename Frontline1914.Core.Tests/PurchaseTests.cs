using Frontline1914.Core;

namespace Frontline1914.Core.Tests;

public class PurchaseTests
{
    [Fact]
    public void Rifle_corps_costs_3()
    {
        Assert.Equal(3, UnitStats.RifleCost);
        Assert.Equal(3, UnitStats.Cost(UnitKind.RifleCorps));
    }

    [Fact]
    public void Gun_battery_costs_4()
    {
        Assert.Equal(4, UnitStats.BatteryCost);
        Assert.Equal(4, UnitStats.Cost(UnitKind.GunBattery));
    }

    [Fact]
    public void Buying_a_rifle_spends_3_and_places_the_unit()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Central, new SequenceDice());
        var before = engine.State.CentralSupply;
        var rifles = engine.State.Front(FrontId.Berlin).Central.Rifles;

        var result = engine.Buy(UnitKind.RifleCorps, FrontId.Berlin);

        Assert.True(result.Ok);
        Assert.Equal(before - 3, engine.State.CentralSupply);
        Assert.Equal(rifles + 1, engine.State.Front(FrontId.Berlin).Central.Rifles);
    }

    [Fact]
    public void Buying_a_battery_spends_4_and_places_the_unit()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Central, new SequenceDice());
        var before = engine.State.CentralSupply;
        var batteries = engine.State.Front(FrontId.Berlin).Central.Batteries;

        var result = engine.Buy(UnitKind.GunBattery, FrontId.Berlin);

        Assert.True(result.Ok);
        Assert.Equal(before - 4, engine.State.CentralSupply);
        Assert.Equal(batteries + 1, engine.State.Front(FrontId.Berlin).Central.Batteries);
    }

    [Fact]
    public void Cannot_buy_without_enough_supply()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Central, new SequenceDice());
        engine.State.CentralSupply = 2;

        var result = engine.Buy(UnitKind.RifleCorps, FrontId.Berlin);

        Assert.False(result.Ok);
        Assert.Equal(2, engine.State.CentralSupply);
    }

    [Fact]
    public void Cannot_place_on_an_enemy_front()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Central, new SequenceDice());

        var result = engine.Buy(UnitKind.RifleCorps, FrontId.Paris);

        Assert.False(result.Ok);
    }
}
