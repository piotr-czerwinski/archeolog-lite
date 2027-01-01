using Archeolog.Engine.Model;
using Archeolog.Engine.Rules;
using Archeolog.Engine.Sessions;
using Godot;

namespace Archeolog.Desktop;

/// <summary>The board with everything around it. It shows the newest view and passes what the player chooses to the game.</summary>
internal sealed partial class TableScreen(IGame game, SoundPlayer sounds) : Control
{
    private const int PanelWidth = 470;
    private readonly BoardView _board = new();
    private readonly Label _status = Ui.Text("", 32, font: Look.Bold);
    private readonly Label _hint = Ui.Text("");
    private readonly VBoxContainer _legend = Ui.Column();
    private Button _scan = null!;
    private GameView? _view;

    /// <summary>What is on the screen now.</summary>
    public GameView? View => _view;

    /// <summary>Where to click to choose the option.</summary>
    public Vector2 PlaceOf(DecisionOption option) => option is StepOption step ? _board.ScreenPlaceOf(step.To) : _scan.GetGlobalRect().GetCenter();

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _board.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _board.OffsetLeft = PanelWidth;
        _board.TilePressed += tile => Choose(new StepOption(tile));
        AddChild(_board);

        _scan = Ui.Button("Scan (Space)", () => Choose(new ScanOption()));
        var panel = Ui.Sheet(
            Ui.Text("Archeolog Lite", 52, font: Look.Title),
            Ui.Text("Find the treasure before your rival does. In your turn take a step to a golden tile, or scan to learn how far the treasure is."),
            Ui.Text("Mountains stop you. After each round the predator takes a step towards the nearest explorer outside a camp. "
                + "If it catches you, you go back to your camp and it goes back to the middle.", 20, Look.Faded),
            new HSeparator(), _status, _hint, _scan, new HSeparator(), _legend,
            new Control { SizeFlagsVertical = SizeFlags.ExpandFill },
            Ui.Text("Esc: pause", 20, Look.Faded));
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.LeftWide);
        panel.CustomMinimumSize = new Vector2(PanelWidth, 0);
        AddChild(panel);
        _hint.Visible = false;
    }

    public override void _Process(double delta)
    {
        if (game.TakeNews() is { } view)
            Show(view);
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Keycode: Key.Space, Pressed: true, Echo: false })
            Choose(new ScanOption());
    }

    private void Choose(DecisionOption option)
    {
        if (_view?.PendingDecision?.AnswerWith(option) is { } answer)
            game.Answer(answer);
    }

    private void Show(GameView view)
    {
        // After a start there is nothing to hear: what came before belongs to the continued game
        foreach (var gameEvent in view.History.Skip(_view?.History.Length ?? view.History.Length))
            sounds.Play(gameEvent);
        if (_view is null)
            ShowLegend(view.Settings);
        _view = view;
        _board.Update(view);
        _scan.Disabled = view.PendingDecision is null;
        _status.Text = view.PendingDecision is not null ? $"Round {view.Round}: your turn" : $"Round {view.Round}: please wait…";
        if (view.WinnerId is { } winner)
            ShowResult(winner == view.ViewerId, view.Round);
    }

    private void ShowResult(bool isWon, int round)
    {
        _status.Text = isWon ? "You win!" : "Your rival wins";
        _status.AddThemeFontSizeOverride("font_size", 60);
        _hint.Text = $"The treasure was found in round {round}. Press Esc to play again or to quit.";
        (_scan.Visible, _hint.Visible) = (false, true);
    }

    /// <summary>What the marks on the board mean.</summary>
    private void ShowLegend(GameSettings settings)
    {
        _legend.AddChild(Ui.Text("What a scan says", 22, font: Look.Bold));
        _legend.AddChild(LegendLine(Reading.Hot, $"0–{settings.HotUpTo} steps away"));
        _legend.AddChild(LegendLine(Reading.Warm, $"{settings.HotUpTo + 1}–{settings.WarmUpTo} steps away"));
        _legend.AddChild(LegendLine(Reading.Cold, $"{settings.WarmUpTo + 1} steps away or more"));
    }

    private static HBoxContainer LegendLine(Reading reading, string meaning)
    {
        var place = new Control { CustomMinimumSize = new Vector2(80, 32) };
        place.AddChild(new MarkNode(reading) { Position = new Vector2(38, 16) });
        var text = Ui.Text(meaning, 22);
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var line = new HBoxContainer();
        line.AddChild(place);
        line.AddChild(text);
        return line;
    }
}
