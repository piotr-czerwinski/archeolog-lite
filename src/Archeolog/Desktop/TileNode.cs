using Archeolog.Engine.Model;
using Archeolog.Engine.Sessions;
using Godot;

namespace Archeolog.Desktop;

/// <summary>One tile of the board: land, a drawing on it, clouds over what is hidden and marks for the player.</summary>
internal sealed partial class TileNode : Node2D
{
    private readonly float _size;
    private readonly Vector2[] _hexagon;
    private readonly Polygon2D _clouds;
    private readonly Polygon2D _light;
    private readonly Line2D _frame;
    private readonly Sprite2D _drawing = new();
    private Terrain _shown = Terrain.Unknown;

    /// <param name="place">Middle of the tile, counted from the middle of the board.</param>
    public TileNode(TileId id, Vector2 place, float size)
    {
        (Id, Position, _size, _hexagon) = (id, place, size, HexagonOf(size));
        AddChild(Textured("land"));
        AddChild(_drawing);
        AddChild(_clouds = Textured("clouds"));
        AddChild(new Line2D { Points = _hexagon, Closed = true, Width = 2, DefaultColor = new Color(Look.Ink, .55f), Antialiased = true });
        AddChild(_light = new Polygon2D { Polygon = HexagonOf(size * .9f) });
        AddChild(_frame = new Line2D { Points = HexagonOf(size * .9f), Closed = true, Width = 6, DefaultColor = Look.Gold, JointMode = Line2D.LineJointMode.Round, Antialiased = true });
        (IsTarget, IsHovered) = (false, false);
    }

    public TileId Id { get; }

    /// <summary>Whether the player can go here now.</summary>
    public bool IsTarget
    {
        get => _frame.Visible;
        set => _frame.Visible = _light.Visible = value;
    }

    public bool IsHovered { set => _light.Color = new Color(Look.Gold, value ? .45f : .12f); }

    public void Update(TileView tile)
    {
        if (tile.Terrain == _shown)
            return;
        _shown = tile.Terrain;
        // Two drawings of each land. The place decides which one is used, so a continued game looks the same
        var version = (Id.Q + Id.R) % 2 == 0 ? 1 : 2;
        _drawing.Texture = Look.Art(tile.Terrain == Terrain.Mountains ? $"mountains-{version}" : $"plains-{version}");
        var (width, height) = tile.Terrain == Terrain.Mountains ? (1.5f, 1.1f) : (.4f, .5f);
        _drawing.Scale = Vector2.One * Math.Min(width * _size / _drawing.Texture.GetWidth(), height * _size / _drawing.Texture.GetHeight());
        _drawing.Position = tile.Terrain == Terrain.Mountains ? Vector2.Zero : new Vector2(-.5f, .3f) * _size;
        CreateTween().TweenProperty(_clouds, "modulate:a", 0, .5);
    }

    /// <summary>A part of one picture as big as the board, cut out where the tile lies. So the paper and the clouds go on from tile to tile.</summary>
    private Polygon2D Textured(string art)
    {
        var texture = Look.Art(art);
        return new Polygon2D { Polygon = _hexagon, Texture = texture, UV = [.. _hexagon.Select(corner => Position + corner + texture.GetSize() / 2)] };
    }

    private static Vector2[] HexagonOf(float size) => [.. Enumerable.Range(0, 6).Select(i => Vector2.FromAngle(Mathf.DegToRad(60 * i - 30)) * size)];
}
