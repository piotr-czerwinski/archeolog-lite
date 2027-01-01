namespace Archeolog.Engine.Model;

/// <summary>What a player knows about the land of a tile. Only <see cref="Mountains"/> cannot be entered.</summary>
public enum Terrain { Unknown, Plains, Mountains }

/// <summary>
/// Place of a tile in axial coordinates: Q grows to the right, R grows down and to the right.
/// A very good explanation with pictures: https://www.redblobgames.com/grids/hexagons/.
/// </summary>
public readonly record struct TileId(int Q, int R)
{
    private static readonly TileId[] Directions = [new(1, 0), new(0, 1), new(-1, 1), new(-1, 0), new(0, -1), new(1, -1)];

    /// <summary>The six tiles around, also those outside the board.</summary>
    public IEnumerable<TileId> Neighbors()
    {
        foreach (var direction in Directions)
            yield return new TileId(Q + direction.Q, R + direction.R);
    }

    /// <summary>Steps in a straight line, as if there were no mountains.</summary>
    public int DistanceTo(TileId other)
    {
        var (q, r) = (Q - other.Q, R - other.R);
        return Math.Max(Math.Max(Math.Abs(q), Math.Abs(r)), Math.Abs(q + r));
    }

    public override string ToString() => $"{Q},{R}";
}

public sealed class Tile(TileId id, Terrain terrain)
{
    public TileId Id => id;
    public bool IsRevealed { get; internal set; }
    /// <summary><see cref="Terrain.Unknown"/> until the tile is revealed, so nobody can look at hidden land by mistake.</summary>
    public Terrain Terrain => IsRevealed ? terrain : Terrain.Unknown;
    /// <summary>The truth, only for the rules.</summary>
    internal bool IsMountain => terrain == Terrain.Mountains;
}

/// <summary>A big hexagon made of tiles. Two explorers start in opposite corners and the predator in the middle.</summary>
public sealed class Board
{
    // Always walked through in the order of this list. The order of a HashSet or a Dictionary is not promised, and a different order
    // means a different game from the same seed.
    private readonly List<Tile> _tiles;

    private Board(int radius, IEnumerable<TileId> ids, HashSet<TileId> mountains)
    {
        _tiles = [.. ids.Select(id => new Tile(id, mountains.Contains(id) ? Terrain.Mountains : Terrain.Plains))];
        Starts = StartsOf(radius);
        foreach (var id in (TileId[])[.. Starts, Lair])
            this[id].IsRevealed = true;
    }

    public IReadOnlyList<Tile> Tiles => _tiles;
    public IReadOnlyList<TileId> Starts { get; }
    /// <summary>Where the predator begins.</summary>
    public static TileId Lair => default;
    public TileId Treasure { get; internal set; }

    // Searches the whole list every time. 37 tiles do not need anything faster. Production code that does it very often would keep
    // the tiles in an array and compute the index from Q and R.
    public Tile this[TileId id] => _tiles.First(t => t.Id == id);
    public bool Contains(TileId id) => _tiles.Any(t => t.Id == id);

    public bool IsPassable(TileId id) => Contains(id) && !this[id].IsMountain;
    /// <summary>Camps, where explorers start, are safe.</summary>
    public bool IsOpenToPredator(TileId id) => IsPassable(id) && !Starts.Contains(id);

    /// <summary>Draws boards until one is fair. It sounds wasteful, but usually one of the first few is good.</summary>
    public static Board Create(GameSettings settings, GameRandom random)
    {
        while (true)
            if (TryCreate(settings, random) is { } board)
                return board;
    }

    private static Board? TryCreate(GameSettings settings, GameRandom random)
    {
        var ids = IdsWithin(settings.Radius);
        var starts = StartsOf(settings.Radius);
        var mountains = random.Shuffled(ids.Where(id => id != Lair && !starts.Contains(id))).Take(settings.Mountains).ToHashSet();
        var board = new Board(settings.Radius, ids, mountains);

        var first = Routes.StepsFrom(starts[0], board.IsPassable);
        var second = Routes.StepsFrom(starts[1], board.IsPassable);
        var predator = Routes.StepsFrom(Lair, board.IsOpenToPredator);
        var passable = ids.Count - mountains.Count;
        if (first.Count < passable || predator.Count < passable - starts.Length)
            return null; // mountains cut off a part of the board
        // A fair place: both explorers have almost the same way to go
        TileId[] places = [.. ids.Where(id => CanHoldTreasure(id, settings) && board.IsPassable(id) && Math.Abs(first[id] - second[id]) <= 1)];
        if (places.Length == 0)
            return null;
        board.Treasure = random.Pick(places);
        return board;
    }

    /// <summary>The part of the rule about the treasure that the players know.</summary>
    public static bool CanHoldTreasure(TileId id, GameSettings settings) =>
        id != Lair && StartsOf(settings.Radius).All(start => start.DistanceTo(id) >= settings.TreasureDistance);

    private static TileId[] StartsOf(int radius) => [new(-radius, 0), new(radius, 0)];

    private static List<TileId> IdsWithin(int radius)
    {
        List<TileId> ids = [];
        for (var r = -radius; r <= radius; r++)
            for (var q = -radius; q <= radius; q++)
                if (new TileId(q, r).DistanceTo(Lair) <= radius)
                    ids.Add(new TileId(q, r));
        return ids;
    }
}
