namespace Archeolog.Engine.Model;

/// <summary>What a player has learned from one scan.</summary>
public sealed record Scan(TileId Tile, Reading Reading);

public sealed class Player(int id, TileId start)
{
    private readonly List<Scan> _scans = [];

    public int Id => id;
    public TileId Start { get; } = start;
    public TileId Tile { get; internal set; } = start;
    /// <summary>Known only to this player.</summary>
    public IReadOnlyList<Scan> Scans => _scans;

    internal void Add(Scan scan) => _scans.Add(scan);
}

/// <summary>The whole truth about a game, also what nobody should see. Only the rules touch it; players get a <see cref="Sessions.GameView"/>.</summary>
public sealed class GameState
{
    private readonly List<GameEvent> _history = [];

    public GameState(GameSettings settings, int seed)
    {
        Settings = settings;
        Random = new GameRandom(seed);
        Board = Board.Create(settings, Random);
        Players = [.. Board.Starts.Select((start, id) => new Player(id, start))];
    }

    public GameSettings Settings { get; }
    public GameRandom Random { get; }
    public Board Board { get; }
    public IReadOnlyList<Player> Players { get; }
    public TileId Predator { get; internal set; } = Board.Lair;
    public int Round { get; internal set; }
    public int? WinnerId { get; internal set; }
    public IReadOnlyList<GameEvent> History => _history;

    public event Action? Recorded;

    internal void Record(GameEvent gameEvent)
    {
        _history.Add(gameEvent);
        Recorded?.Invoke();
    }
}
