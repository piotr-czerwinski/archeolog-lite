using Godot;

namespace Archeolog.Desktop;

/// <summary>The round part of a picture that is visible on a piece.</summary>
/// <param name="Center">What is in the middle of the piece, from 0 to 1.</param>
/// <param name="Zoom">Half of the visible part, from 0 to .5.</param>
internal sealed record PiecePicture(Texture2D Art, Vector2 Center, float Zoom);

/// <summary>A round piece with a picture: an explorer, the predator or the treasure.</summary>
internal sealed partial class PieceNode : Node2D
{
    private Vector2? _target;

    public PieceNode(PiecePicture picture, Color color, float radius, bool hasSpikes = false)
    {
        var circle = CircleOf(radius);
        AddChild(new Polygon2D { Polygon = CircleOf(radius * 1.15f), Color = new Color(0, 0, 0, .4f), Position = new Vector2(0, radius * .2f) });
        // The predator has a different outline too, because colour alone must not carry the meaning
        AddChild(new Polygon2D { Polygon = hasSpikes ? SpikesOf(radius * 1.45f) : CircleOf(radius * 1.2f), Color = color });
        AddChild(new Polygon2D { Polygon = CircleOf(radius * 1.07f), Color = Look.Paper });
        AddChild(new Polygon2D
        {
            Polygon = circle,
            Texture = picture.Art,
            UV = [.. circle.Select(p => (picture.Center + p / radius * picture.Zoom) * picture.Art.GetSize())],
        });
    }

    public void MoveTo(Vector2 place)
    {
        if (_target == place)
            return;
        if (_target is null)
            Position = place; // the first place is not a move
        else
            CreateTween().TweenProperty(this, "position", place, .4).SetTrans(Tween.TransitionType.Sine);
        _target = place;
    }

    private static Vector2[] CircleOf(float radius) => [.. Enumerable.Range(0, 40).Select(i => Vector2.FromAngle(Mathf.Tau * i / 40) * radius)];

    private static Vector2[] SpikesOf(float radius) =>
        [.. Enumerable.Range(0, 24).Select(i => Vector2.FromAngle(Mathf.Tau * i / 24) * (i % 2 == 0 ? radius : radius * .8f))];
}
