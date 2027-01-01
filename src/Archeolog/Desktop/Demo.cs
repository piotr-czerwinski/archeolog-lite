using Archeolog.Engine.Agents;
using Archeolog.Engine.Model;
using Archeolog.Engine.Sessions;
using Godot;

namespace Archeolog.Desktop;

/// <summary>
/// The game that plays itself. A bot decides for the person, and a drawn hand goes to the place and clicks. The clicks are real:
/// they take the same way as clicks of a mouse, so this also shows that the whole screen works.
/// </summary>
internal sealed partial class Demo(TableScreen table) : Node2D
{
    private static readonly Vector2[] Arrow = [new(0, 0), new(0, 50), new(12, 39), new(21, 59), new(31, 54), new(22, 35), new(38, 35)];
    private readonly HeuristicAgent _bot = new(new GameRandom(Random.Shared.Next()));
    private int _lastDecisionId;

    /// <summary>Whether the program was started with "-- --demo".</summary>
    public static bool IsRequested => OS.GetCmdlineUserArgs().Contains("--demo");

    public override void _Ready() => Position = GetViewportRect().Size / 2;

    public override void _Process(double delta)
    {
        if (table.View is { PendingDecision: { } decision } view && decision.Id != _lastDecisionId)
        {
            _lastDecisionId = decision.Id;
            Play(view);
        }
    }

    public override void _Draw()
    {
        DrawColoredPolygon(Arrow, Colors.White);
        DrawPolyline([.. Arrow, Arrow[0]], Look.Ink, 4, antialiased: true);
    }

    private void Play(GameView view)
    {
        var decision = view.PendingDecision!;
        var choice = _bot.DecideAsync(view, decision, CancellationToken.None).AsTask().Result; // a bot answers at once, so nothing waits here
        var place = table.PlaceOf(decision.Options[choice]);

        var tween = CreateTween();
        tween.TweenProperty(this, "position", place, .7).SetTrans(Tween.TransitionType.Sine);
        tween.TweenCallback(Callable.From(() => Send(new InputEventMouseMotion { Position = place }))); // the tile lights up
        tween.TweenProperty(this, "scale", Vector2.One * .75f, .2);
        tween.TweenCallback(Callable.From(() => Click(place)));
        tween.TweenProperty(this, "scale", Vector2.One, .1);
    }

    private void Click(Vector2 place)
    {
        foreach (var isPressed in (bool[])[true, false])
            Send(new InputEventMouseButton { Position = place, ButtonIndex = MouseButton.Left, Pressed = isPressed });
    }

    private void Send(InputEvent input) => GetViewport().PushInput(input, inLocalCoords: true);
}
