namespace Archeolog.Engine.Model;

/// <summary>The numbers of the rules. They come from game.json, so the game can be tuned without touching the code.</summary>
public sealed record GameSettings
{
    /// <summary>Tiles from the middle of the board to its edge.</summary>
    public required int Radius { get; init; }
    public required int Mountains { get; init; }
    /// <summary>The treasure lies at least this far from both starting tiles. Players know it.</summary>
    public required int TreasureDistance { get; init; }
    /// <summary>The longest distance that a scan calls hot.</summary>
    public required int HotUpTo { get; init; }
    /// <summary>The longest distance that a scan calls warm. Everything farther is cold.</summary>
    public required int WarmUpTo { get; init; }

    public Reading ReadingAt(int distance) =>
        distance <= HotUpTo ? Reading.Hot
        : distance <= WarmUpTo ? Reading.Warm
        : Reading.Cold;
}

/// <summary>What a scan says about the distance to the treasure.</summary>
public enum Reading { Hot, Warm, Cold }
