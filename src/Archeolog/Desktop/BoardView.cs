using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;
using Archeolog.Engine.Sessions;
using Godot;

namespace Archeolog.Desktop;

/// <summary>
/// Draws the planet and says which tile was clicked. It knows no rules: what lights up comes from the options of the decision.
/// It does not know either whether the game runs here or on a server.
/// </summary>
internal sealed partial class BoardView : Control
{
    /// <summary>From the middle of a tile to its corner.</summary>
    private const float TileSize = 88;
    private readonly Dictionary<TileId, TileNode> _tiles = [];
    private readonly Dictionary<int, PieceNode> _pawns = [];
    private readonly Node2D _middle = new();
    private readonly Node2D _tileLayer = new();
    private readonly Node2D _pieceLayer = new();
    private readonly Node2D _markLayer = new();
    private readonly PieceNode _predator = new(new PiecePicture(Look.Art("predator"), new Vector2(.5f, .5f), .38f), Look.Danger, TileSize * .34f, hasSpikes: true);
    private TileNode? _hovered;
    private int _marks;
    private bool _showsTreasure;

    public BoardView()
    {
        AddChild(_middle);
        foreach (var layer in (Node2D[])[_tileLayer, _pieceLayer, _markLayer])
            _middle.AddChild(layer);
        _pieceLayer.AddChild(_predator);
        Resized += () => _middle.Position = Size / 2;
        MouseExited += () => Hover(null);
    }

    public event Action<TileId>? TilePressed;

    public void Update(GameView view)
    {
        if (_tiles.Count == 0)
            Build(view);
        var targets = view.PendingDecision?.Options.OfType<StepOption>().Select(o => o.To).ToHashSet() ?? [];
        foreach (var tile in view.Tiles)
        {
            _tiles[tile.Id].Update(tile);
            _tiles[tile.Id].IsTarget = targets.Contains(tile.Id);
        }
        foreach (var player in view.Players)
            _pawns[player.Id].MoveTo(PlaceOf(player.Tile) + PawnOffset(view, player));
        _predator.MoveTo(PlaceOf(view.Predator));
        AddMarks(view);
        ShowTreasure(view);
    }

    /// <summary>The middle of the tile on the screen.</summary>
    public Vector2 ScreenPlaceOf(TileId tile) => _tiles[tile].GlobalPosition;

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouse mouse)
            Hover(TileUnder(mouse.Position));
        if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } && _hovered is { IsTarget: true } tile)
            TilePressed?.Invoke(tile.Id);
    }

    private void Build(GameView view)
    {
        foreach (var tile in view.Tiles)
            _tileLayer.AddChild(_tiles[tile.Id] = new TileNode(tile.Id, PlaceOf(tile.Id), TileSize));
        foreach (var player in view.Players)
        {
            var face = new PiecePicture(Look.Portrait(player.Id), new Vector2(.54f, .31f), .28f);
            _pieceLayer.AddChild(_pawns[player.Id] = new PieceNode(face, Look.Player(player.Id), TileSize * .32f));
        }
    }

    /// <summary>A scan stays true until the end of the game, so its result stays on the board.</summary>
    private void AddMarks(GameView view)
    {
        foreach (var scan in view.Scans.Skip(_marks))
            _markLayer.AddChild(new MarkNode(scan.Reading) { Position = PlaceOf(scan.Tile) + new Vector2(0, TileSize * .64f) });
        _marks = view.Scans.Length;
    }

    private void ShowTreasure(GameView view)
    {
        if (_showsTreasure || view.History.OfType<TreasureFound>().FirstOrDefault() is not { } found)
            return;
        _showsTreasure = true;
        var treasure = new PieceNode(new PiecePicture(Look.Art("treasure"), new Vector2(.5f, .53f), .4f), Look.Gold, TileSize * .5f);
        treasure.MoveTo(PlaceOf(found.Tile) - new Vector2(0, TileSize * .2f));
        _pieceLayer.AddChild(treasure);
        _pieceLayer.MoveChild(treasure, 0); // under the explorer who has found it
    }

    // Changes axial coordinates into pixels, see https://www.redblobgames.com/grids/hexagons/#hex-to-pixel
    private static Vector2 PlaceOf(TileId tile) => new Vector2(Mathf.Sqrt(3) * (tile.Q + tile.R / 2f), 1.5f * tile.R) * TileSize;

    /// <summary>An explorer stands in the middle and makes room only for the other one or for the treasure.</summary>
    private static Vector2 PawnOffset(GameView view, PlayerView player)
    {
        var isShared = view.Players.Count(p => p.Tile == player.Tile) > 1 || view.WinnerId == player.Id;
        return isShared ? new Vector2(TileSize * (player.Id == 0 ? -.3f : .3f), 0) : Vector2.Zero;
    }

    /// <summary>Every point of a hexagon is nearer to its middle than to any other, so it is enough to find the nearest middle.</summary>
    private TileNode? TileUnder(Vector2 mouse)
    {
        float DistanceTo(TileNode tile) => tile.Position.DistanceTo(mouse - _middle.Position);
        var nearest = _tiles.Values.MinBy(DistanceTo);
        return nearest is not null && DistanceTo(nearest) < TileSize ? nearest : null;
    }

    private void Hover(TileNode? tile)
    {
        _hovered?.IsHovered = false;
        _hovered = tile;
        _hovered?.IsHovered = true;
    }
}
