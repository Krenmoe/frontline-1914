using Frontline1914.Core;

namespace Frontline1914.App.Services;

public sealed class FileCampaignStore : ICampaignStore
{
    private readonly string _path;

    public FileCampaignStore()
    {
        _path = Path.Combine(FileSystem.AppDataDirectory, "frontline-1914-campaign.json");
    }

    public bool Exists() => File.Exists(_path);

    public async Task SaveAsync(GameState state)
    {
        var json = CampaignSerializer.ToJson(state);
        var tmp = _path + ".tmp";
        await File.WriteAllTextAsync(tmp, json);
        File.Copy(tmp, _path, overwrite: true);
        File.Delete(tmp);
    }

    public async Task<GameState?> LoadAsync()
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        var json = await File.ReadAllTextAsync(_path);
        return CampaignSerializer.FromJson(json);
    }

    public Task ClearAsync()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }

        return Task.CompletedTask;
    }
}
