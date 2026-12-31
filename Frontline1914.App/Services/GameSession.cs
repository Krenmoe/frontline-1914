using Frontline1914.Core;

namespace Frontline1914.App.Services;

public sealed class GameSession
{
    private readonly ICampaignStore _store;
    private readonly IDice _dice = new SystemDice();

    public GameSession(ICampaignStore store)
    {
        _store = store;
    }

    public GameEngine? Engine { get; private set; }
    public GameState? State => Engine?.State;
    public bool HasSave { get; private set; }
    public string? LastError { get; private set; }
    public FrontId? Selected { get; set; }
    public FrontId? MarchFrom { get; set; }
    public int MarchRifles { get; set; } = 1;
    public int MarchBatteries { get; set; }
    public FrontId Placement { get; set; } = FrontId.Berlin;
    public string Status { get; set; } = "";

    public event Action? Changed;

    public async Task InitializeAsync()
    {
        HasSave = _store.Exists();
        Notify();
        await Task.CompletedTask;
    }

    public async Task NewGameAsync(GameMode mode, Side humanSide)
    {
        Engine = GameEngine.NewCampaign(mode, humanSide, _dice);
        Selected = null;
        MarchFrom = null;
        Placement = humanSide == Side.Central ? FrontId.Berlin : FrontId.Paris;
        LastError = null;
        Status = "";
        Engine.PlayAiTurnIfNeeded();
        await AutosaveAsync();
        Notify();
    }

    public async Task<bool> ContinueAsync()
    {
        try
        {
            var loaded = await _store.LoadAsync();
            if (loaded is null)
            {
                HasSave = false;
                return false;
            }

            Engine = new GameEngine(loaded, _dice);
            Engine.PlayAiTurnIfNeeded();
            HasSave = true;
            LastError = null;
            Notify();
            return true;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            Notify();
            return false;
        }
    }

    public async Task ResetAsync()
    {
        await _store.ClearAsync();
        Engine = null;
        HasSave = false;
        Selected = null;
        MarchFrom = null;
        Notify();
    }

    public async Task Act(Func<GameEngine, ActionResult> action)
    {
        if (Engine is null)
        {
            return;
        }

        var result = action(Engine);
        Status = result.Message;
        if (!result.Ok)
        {
            Notify();
            return;
        }

        Engine.PlayAiTurnIfNeeded();
        await AutosaveAsync();
        Notify();
    }

    public async Task FightAsync()
    {
        if (Engine is null)
        {
            return;
        }

        var result = Engine.FightRound();
        Status = result.Message;
        if (result.Ok)
        {
            Engine.PlayAiTurnIfNeeded();
            await AutosaveAsync();
        }

        Notify();
    }

    public void Notify() => Changed?.Invoke();

    private async Task AutosaveAsync()
    {
        if (Engine is null)
        {
            return;
        }

        await _store.SaveAsync(Engine.State);
        HasSave = true;
    }
}
