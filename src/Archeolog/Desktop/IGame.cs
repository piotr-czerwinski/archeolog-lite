using Archeolog.Engine.Rules;
using Archeolog.Engine.Sessions;

namespace Archeolog.Desktop;

// This is the socket for a network. The screen knows only this interface, so a game on a server would be one more class next to LocalGame:
// Answer would send a message and TakeNews would return the last view that has come. Nothing in Engine/ or BoardView would change.
// WireTests.cs plays such a game.
/// <summary>What the table needs to know about a game, no matter where it runs.</summary>
internal interface IGame : IAsyncDisposable
{
    // Asked in every frame instead of an event: the game changes on another thread, and Godot allows to touch the screen only from its own
    /// <summary>The newest view, or null when nothing has changed since the last call.</summary>
    GameView? TakeNews();

    void Answer(Answer answer);
}
