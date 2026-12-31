using System.Text.Json;
using System.Text.Json.Serialization;

namespace Frontline1914.Core;

public static class CampaignSerializer
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string ToJson(GameState state) =>
        JsonSerializer.Serialize(state, Options);

    public static GameState FromJson(string json)
    {
        var state = JsonSerializer.Deserialize<GameState>(json, Options)
                    ?? throw new InvalidOperationException("Campaign JSON was empty.");

        if (state.Version != GameState.CurrentVersion)
        {
            throw new InvalidOperationException($"Unsupported campaign version {state.Version}.");
        }

        if (state.Fronts.Count != MapCatalog.FrontCount)
        {
            throw new InvalidOperationException("Campaign is missing fronts.");
        }

        return state;
    }
}
