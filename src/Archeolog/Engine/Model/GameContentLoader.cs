using System.Text.Json;
using Archeolog.Engine.Sessions;

namespace Archeolog.Engine.Model;

/// <summary>Everything that game.json says.</summary>
public sealed record GameContent(GameSettings Settings, GamePace Pace);

/// <summary>Reads game.json, which is compiled into the program.</summary>
public static class GameContentLoader
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { RespectRequiredConstructorParameters = true };

    public static GameContent Load()
    {
        using var file = typeof(GameContentLoader).Assembly.GetManifestResourceStream("game.json")!;
        var content = JsonSerializer.Deserialize<GameContent>(file, Options)!;
        Validate(content.Settings);
        return content;
    }

    /// <summary>A mistake in the file should stop the game at once and not in the middle of play.</summary>
    internal static void Validate(GameSettings settings)
    {
        if (settings.Radius < 2)
            throw new InvalidDataException("The board is too small: radius must be at least 2.");
        if (settings.Mountains < 0 || settings.Mountains > settings.Radius * 4)
            throw new InvalidDataException("With so many mountains it may be impossible to build a board.");
        if (settings.TreasureDistance < 1 || settings.TreasureDistance > settings.Radius)
            throw new InvalidDataException("There is no place for the treasure: treasureDistance must be between 1 and radius.");
        if (settings.HotUpTo >= settings.WarmUpTo)
            throw new InvalidDataException("hotUpTo must be smaller than warmUpTo.");
    }
}
