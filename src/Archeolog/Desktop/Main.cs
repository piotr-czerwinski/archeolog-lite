using Archeolog.Engine.Model;
using Godot;

namespace Archeolog.Desktop;

/// <summary>The start of the program. There is no menu: it continues the last game or begins a new one.</summary>
public sealed partial class Main : Control
{
    private readonly GameContent _content = GameContentLoader.Load();
    // A demo leaves the saved game of the player alone
    private readonly SavedGameFile _file = new(Demo.IsRequested ? Path.Combine(Path.GetTempPath(), "archeolog-lite-demo.json") : SavedGameFile.UsualPath);
    private readonly SoundPlayer _sounds = new();
    private IGame? _game;
    private TableScreen? _table;
    private PauseScreen? _pause;

    public override void _Ready()
    {
        AddChild(_sounds);
        Play(Demo.IsRequested ? LocalGame.New(_content, _file) : LocalGame.Continue(_content, _file));
    }

    public override void _Input(InputEvent @event)
    {
        if (!@event.IsActionPressed("ui_cancel"))
            return;
        if (_pause is null)
            Pause();
        else
            Resume();
    }

    private void Play(IGame game)
    {
        _table?.QueueFree();
        _ = _game?.DisposeAsync().AsTask(); // nobody has to wait until the old game stops
        _game = game;
        AddChild(_table = new TableScreen(game, _sounds));
        if (Demo.IsRequested)
            _table.AddChild(new Demo(_table));
    }

    private void Pause()
    {
        _sounds.IsPaused = true;
        // Without it Space would scan under the menu
        _table!.ProcessMode = ProcessModeEnum.Disabled;
        AddChild(_pause = new PauseScreen(Resume, Restart, () => GetTree().Quit()));
    }

    private void Resume()
    {
        _sounds.IsPaused = false;
        _table!.ProcessMode = ProcessModeEnum.Inherit;
        _pause!.QueueFree();
        _pause = null;
    }

    private void Restart()
    {
        Resume();
        Play(LocalGame.New(_content, _file));
    }
}
