using Godot;

namespace Archeolog.Desktop;

/// <summary>Lies over the table and takes all clicks. The game itself needs no pause: it ends the turn of the bot and waits for the player.</summary>
internal sealed partial class PauseScreen(Action onResume, Action onRestart, Action onQuit) : Control
{
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade = new ColorRect { Color = new Color(Look.Night, .7f) };
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(shade);

        var title = Ui.Text("Paused", 52, font: Look.Title);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        var sheet = Ui.Sheet(title, Ui.Button("Resume", onResume), Ui.Button("Restart", onRestart), Ui.Button("Quit game", onQuit));
        sheet.CustomMinimumSize = new Vector2(460, 0);
        var middle = new CenterContainer();
        middle.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        middle.AddChild(sheet);
        AddChild(middle);
    }
}
