using Archeolog.Engine.Model;
using Godot;

namespace Archeolog.Desktop;

/// <summary>Music in a loop and two effects.</summary>
internal sealed partial class SoundPlayer : Node
{
    private readonly AudioStreamPlayer _music = new() { Stream = GD.Load<AudioStreamOggVorbis>("res://Sound/music.ogg"), VolumeDb = -14 };
    private readonly AudioStreamPlayer _step = new() { Stream = GD.Load<AudioStream>("res://Sound/step.wav"), VolumeDb = -4 };
    private readonly AudioStreamPlayer _find = new() { Stream = GD.Load<AudioStream>("res://Sound/find.wav"), VolumeDb = -4 };

    public bool IsPaused { set => _music.StreamPaused = value; }

    public override void _Ready()
    {
        foreach (var player in (AudioStreamPlayer[])[_music, _step, _find])
            AddChild(player);
        ((AudioStreamOggVorbis)_music.Stream).Loop = true;
        _music.Play();
    }

    public void Play(GameEvent gameEvent)
    {
        if (gameEvent is PawnMoved or PredatorMoved)
            _step.Play();
        else if (gameEvent is TreasureFound)
            _find.Play();
    }
}
