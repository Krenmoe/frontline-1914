using Frontline1914.Core;

namespace Frontline1914.App.Services;

public interface ICampaignStore
{
    bool Exists();
    Task SaveAsync(GameState state);
    Task<GameState?> LoadAsync();
    Task ClearAsync();
}
