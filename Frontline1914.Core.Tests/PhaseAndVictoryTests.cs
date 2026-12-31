using Frontline1914.Core;

namespace Frontline1914.Core.Tests;

public class PhaseAndVictoryTests
{
    [Fact]
    public void Campaign_opens_in_Purchase_for_Central()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Central, new SequenceDice());

        Assert.Equal(GamePhase.Purchase, engine.State.Phase);
        Assert.Equal(Side.Central, engine.State.ActiveSide);
        Assert.Equal(18, engine.State.Fronts.Count);
        Assert.Equal(MapCatalog.StartingIncome(Side.Central), engine.State.CentralSupply);
        Assert.Equal(MapCatalog.StartingIncome(Side.Entente), engine.State.EntenteSupply);
    }

    [Fact]
    public void Phase_flow_is_Purchase_March_Battle_Supply_then_handoff()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Central, new SequenceDice());

        Assert.True(engine.EndPurchase().Ok);
        Assert.Equal(GamePhase.March, engine.State.Phase);

        Assert.True(engine.EndMarch().Ok);
        Assert.Equal(GamePhase.Battle, engine.State.Phase);

        Assert.True(engine.EndBattle().Ok);
        Assert.Equal(GamePhase.Supply, engine.State.Phase);
        Assert.NotNull(engine.State.LastSupply);
        Assert.True(engine.State.LastSupply!.Income > 0);

        Assert.True(engine.ConfirmSupply().Ok);
        Assert.Equal(GamePhase.Handoff, engine.State.Phase);
        Assert.Equal(Side.Entente, engine.State.ActiveSide);

        Assert.True(engine.ConfirmHandoff().Ok);
        Assert.Equal(GamePhase.Purchase, engine.State.Phase);
        Assert.Equal(Side.Entente, engine.State.ActiveSide);
    }

    [Fact]
    public void Solo_mode_skips_handoff_and_starts_the_next_purchase()
    {
        var engine = GameEngine.NewCampaign(GameMode.Solo, Side.Central, new SequenceDice());
        engine.EndPurchase();
        engine.EndMarch();
        engine.EndBattle();
        engine.ConfirmSupply();

        Assert.Equal(GamePhase.Purchase, engine.State.Phase);
        Assert.Equal(Side.Entente, engine.State.ActiveSide);
        Assert.True(engine.State.IsAiTurn);
    }

    [Fact]
    public void March_requires_adjacency_and_ready_units()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Central, new SequenceDice());
        engine.EndPurchase();

        Assert.False(engine.March(FrontId.Berlin, FrontId.Paris, 1, 0).Ok);
        Assert.True(engine.March(FrontId.Berlin, FrontId.Levant, 1, 0).Ok is false);
        Assert.True(engine.March(FrontId.Berlin, FrontId.Rhine, 1, 0).Ok);

        var readyOnRhine = engine.State.Front(FrontId.Rhine).CentralReadyRifles;
        var arrived = engine.State.Front(FrontId.Rhine).Central.Rifles;
        Assert.Equal(arrived - 1, readyOnRhine);
    }

    [Fact]
    public void Entente_wins_by_holding_Berlin_and_Vienna()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Entente, new SequenceDice());
        Give(engine, FrontId.Berlin, Side.Entente);
        Give(engine, FrontId.Vienna, Side.Entente);

        Assert.Equal(Side.Entente, engine.EvaluateVictory());
    }

    [Fact]
    public void Entente_wins_by_holding_Berlin_and_Constantinople()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Entente, new SequenceDice());
        Give(engine, FrontId.Berlin, Side.Entente);
        Give(engine, FrontId.Constantinople, Side.Entente);

        Assert.Equal(Side.Entente, engine.EvaluateVictory());
    }

    [Fact]
    public void Entente_does_not_win_with_Berlin_alone()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Entente, new SequenceDice());
        Give(engine, FrontId.Berlin, Side.Entente);

        Assert.Null(engine.EvaluateVictory());
    }

    [Fact]
    public void Central_wins_by_holding_Paris_and_London()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Central, new SequenceDice());
        Give(engine, FrontId.Paris, Side.Central);
        Give(engine, FrontId.London, Side.Central);

        Assert.Equal(Side.Central, engine.EvaluateVictory());
    }

    [Fact]
    public void Central_wins_by_holding_Paris_and_Rome()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Central, new SequenceDice());
        Give(engine, FrontId.Paris, Side.Central);
        Give(engine, FrontId.Rome, Side.Central);

        Assert.Equal(Side.Central, engine.EvaluateVictory());
    }

    [Fact]
    public void Central_does_not_win_with_Petrograd_and_Rome_only()
    {
        var engine = GameEngine.NewCampaign(GameMode.Hotseat, Side.Central, new SequenceDice());
        Give(engine, FrontId.Petrograd, Side.Central);
        Give(engine, FrontId.Rome, Side.Central);

        Assert.Null(engine.EvaluateVictory());
    }

    [Fact]
    public void Map_has_eighteen_fronts_and_symmetric_adjacency()
    {
        Assert.Equal(18, MapCatalog.Fronts.Count);
        foreach (var front in MapCatalog.Fronts)
        {
            foreach (var n in front.Neighbors)
            {
                Assert.True(MapCatalog.AreAdjacent(n, front.Id), $"{n} should neighbor {front.Id}");
            }
        }
    }

    private static void Give(GameEngine engine, FrontId id, Side side)
    {
        var front = engine.State.Front(id);
        front.Owner = side;
        front.Central = new UnitStack();
        front.Entente = new UnitStack();
        front.Stack(side).Rifles = 2;
    }
}
