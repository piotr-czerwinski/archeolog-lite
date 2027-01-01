using System.Collections.Immutable;
using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;

namespace Archeolog.Engine.Sessions;

/// <summary>
/// An immutable picture of the game as one player sees it. It never contains hidden information, so it may be drawn, sent over a network
/// or given to a bot. Because it never changes, any thread may read it without a lock.
/// </summary>
public sealed record GameView
{
    public required int ViewerId { get; init; }
    public required GameSettings Settings { get; init; }
    public required int Round { get; init; }
    public required ImmutableArray<TileView> Tiles { get; init; }
    public required ImmutableArray<PlayerView> Players { get; init; }
    public required TileId Predator { get; init; }
    /// <summary>Scans of the viewer. The rival sees only that they were made.</summary>
    public required ImmutableArray<Scan> Scans { get; init; }
    public required ImmutableArray<GameEvent> History { get; init; }
    public required int? WinnerId { get; init; }
    /// <summary>The question to answer. Null when the game waits for somebody else or shows what has just happened.</summary>
    public required Decision? PendingDecision { get; init; }

    internal static GameView Create(GameState state, int viewerId, Decision? pending) => new()
    {
        ViewerId = viewerId,
        Settings = state.Settings,
        Round = state.Round,
        Tiles = [.. state.Board.Tiles.Select(t => new TileView(t.Id, t.Terrain))],
        Players = [.. state.Players.Select(p => new PlayerView(p.Id, p.Tile))],
        Predator = state.Predator,
        Scans = [.. state.Players[viewerId].Scans],
        History = [.. state.History],
        WinnerId = state.WinnerId,
        PendingDecision = pending?.PlayerId == viewerId ? pending : null,
    };
}

/// <param name="Terrain"><see cref="Terrain.Unknown"/> while the tile is hidden.</param>
public sealed record TileView(TileId Id, Terrain Terrain);

public sealed record PlayerView(int Id, TileId Tile);
