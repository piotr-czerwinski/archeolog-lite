using System.Text.Json.Serialization;

namespace Archeolog.Engine.Model;

// Events tell what has happened; they do not drive the game. The sounds read them, and so could a log, statistics or a replay.
// The attributes let an event travel as JSON with the name of its type. The game on one computer does not need them, a server would.
/// <summary>A fact that both players may know.</summary>
[JsonDerivedType(typeof(TileRevealed), nameof(TileRevealed))]
[JsonDerivedType(typeof(PawnMoved), nameof(PawnMoved))]
[JsonDerivedType(typeof(ScanMade), nameof(ScanMade))]
[JsonDerivedType(typeof(TreasureFound), nameof(TreasureFound))]
[JsonDerivedType(typeof(PredatorMoved), nameof(PredatorMoved))]
[JsonDerivedType(typeof(PawnCaught), nameof(PawnCaught))]
public abstract record GameEvent;

public sealed record TileRevealed(int PlayerId, TileId Tile, Terrain Terrain) : GameEvent;
public sealed record PawnMoved(int PlayerId, TileId To) : GameEvent;
/// <summary>Everybody sees that the player scans, but the reading is a secret, see <see cref="Player.Scans"/>.</summary>
public sealed record ScanMade(int PlayerId, TileId Tile) : GameEvent;
public sealed record TreasureFound(int PlayerId, TileId Tile) : GameEvent;
public sealed record PredatorMoved(TileId To) : GameEvent;
public sealed record PawnCaught(int PlayerId, TileId Tile) : GameEvent;
