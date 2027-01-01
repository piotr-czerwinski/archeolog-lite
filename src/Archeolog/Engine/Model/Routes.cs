namespace Archeolog.Engine.Model;

/// <summary>Finds ways around mountains.</summary>
public static class Routes
{
    // Breadth-first search: first all tiles one step away, then all tiles two steps away and so on. It is enough here, because every step
    // costs the same. If some terrains cost more than others, this would give wrong results and the algorithm of Dijkstra would be needed.
    /// <summary>How many steps it takes to walk from the start to every tile that can be reached.</summary>
    public static Dictionary<TileId, int> StepsFrom(TileId start, Func<TileId, bool> canEnter)
    {
        var steps = new Dictionary<TileId, int> { [start] = 0 };
        var toVisit = new Queue<TileId>([start]);
        while (toVisit.TryDequeue(out var tile))
            foreach (var next in tile.Neighbors())
                if (!steps.ContainsKey(next) && canEnter(next))
                {
                    steps[next] = steps[tile] + 1;
                    toVisit.Enqueue(next);
                }
        return steps;
    }
}
