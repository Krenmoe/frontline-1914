using Frontline1914.Core;

namespace Frontline1914.Core.Tests;

public class AiAndSaveTests
{
    [Fact]
    public void Ai_purchase_only_spends_available_supply_on_owned_fronts()
    {
        var engine = GameEngine.NewCampaign(GameMode.Solo, Side.Central, new SystemDice(new Random(7)));
        engine.EndPurchase();
        engine.EndMarch();
        engine.EndBattle();
        engine.ConfirmSupply();
        Assert.Equal(Side.Entente, engine.State.ActiveSide);

        var before = engine.State.EntenteSupply;
        StaffAi.Purchase(engine);

        Assert.True(engine.State.EntenteSupply >= 0);
        Assert.True(engine.State.EntenteSupply < before || before < UnitStats.RifleCost);
        foreach (var front in engine.State.Fronts)
        {
            if (front.Owner != Side.Entente)
            {
                Assert.True(front.Entente.IsEmpty || front.IsContested);
            }
        }
    }

    [Fact]
    public void Ai_march_only_uses_adjacent_legal_moves()
    {
        var engine = GameEngine.NewCampaign(GameMode.Solo, Side.Central, new SystemDice(new Random(11)));
        engine.EndPurchase();
        engine.EndMarch();
        engine.EndBattle();
        engine.ConfirmSupply();
        StaffAi.Purchase(engine);
        engine.EndPurchase();

        var snapshot = engine.State.Clone();
        StaffAi.March(engine);

        foreach (var front in engine.State.Fronts)
        {
            Assert.True(front.Entente.Rifles >= 0);
            Assert.True(front.Entente.Batteries >= 0);
            Assert.True(front.Central.Rifles >= 0);
            Assert.True(front.Central.Batteries >= 0);
        }

        var beforeUnits = snapshot.Fronts.Sum(f => f.Entente.Total);
        var afterUnits = engine.State.Fronts.Sum(f => f.Entente.Total);
        Assert.Equal(beforeUnits, afterUnits);
    }

    [Fact]
    public void Ai_full_turn_leaves_a_legal_human_purchase()
    {
        var dice = new SystemDice(new Random(21));
        var engine = GameEngine.NewCampaign(GameMode.Solo, Side.Central, dice);
        engine.EndPurchase();
        engine.EndMarch();
        engine.EndBattle();
        engine.ConfirmSupply();

        engine.PlayAiTurnIfNeeded();

        Assert.Equal(GamePhase.Purchase, engine.State.Phase);
        Assert.Equal(Side.Central, engine.State.ActiveSide);
        Assert.False(engine.State.IsAiTurn);
        Assert.Equal(18, engine.State.Fronts.Count);
        Assert.All(engine.State.Fronts, f =>
        {
            Assert.True(f.Central.Rifles >= 0 && f.Central.Batteries >= 0);
            Assert.True(f.Entente.Rifles >= 0 && f.Entente.Batteries >= 0);
        });
    }

    [Fact]
    public void Ai_can_open_when_human_plays_Entente()
    {
        var engine = GameEngine.NewCampaign(GameMode.Solo, Side.Entente, new SystemDice(new Random(3)));
        Assert.True(engine.State.IsAiTurn);

        engine.PlayAiTurnIfNeeded();

        Assert.Equal(Side.Entente, engine.State.ActiveSide);
        Assert.Equal(GamePhase.Purchase, engine.State.Phase);
    }

    [Fact]
    public void Save_and_load_round_trip_preserves_campaign()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Central, new SequenceDice());
        engine.Buy(UnitKind.RifleCorps, FrontId.Berlin);
        engine.Buy(UnitKind.GunBattery, FrontId.Vienna);
        engine.EndPurchase();
        engine.March(FrontId.Belgium, FrontId.Channel, 1, 0);

        var json = CampaignSerializer.ToJson(engine.State);
        var loaded = CampaignSerializer.FromJson(json);

        Assert.Equal(engine.State.Phase, loaded.Phase);
        Assert.Equal(engine.State.ActiveSide, loaded.ActiveSide);
        Assert.Equal(engine.State.CentralSupply, loaded.CentralSupply);
        Assert.Equal(engine.State.EntenteSupply, loaded.EntenteSupply);
        Assert.Equal(engine.State.TurnNumber, loaded.TurnNumber);
        Assert.Equal(engine.State.Mode, loaded.Mode);
        Assert.Equal(18, loaded.Fronts.Count);
        Assert.Equal(
            engine.State.Front(FrontId.Berlin).Central.Rifles,
            loaded.Front(FrontId.Berlin).Central.Rifles);
        Assert.Equal(
            engine.State.Front(FrontId.Vienna).Central.Batteries,
            loaded.Front(FrontId.Vienna).Central.Batteries);
        Assert.Equal(
            engine.State.Front(FrontId.Channel).Central.Rifles,
            loaded.Front(FrontId.Channel).Central.Rifles);
        Assert.Equal(engine.State.Log.Count, loaded.Log.Count);
    }

    [Fact]
    public void Loaded_campaign_can_continue_the_same_phase()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Central, new SequenceDice());
        engine.EndPurchase();
        var json = CampaignSerializer.ToJson(engine.State);
        var loaded = CampaignSerializer.FromJson(json);
        var resumed = new GameEngine(loaded, new SequenceDice());

        Assert.Equal(GamePhase.March, resumed.State.Phase);
        Assert.True(resumed.March(FrontId.Rhine, FrontId.Paris, 1, 0).Ok);
    }
}
