namespace Archeolog.Engine.Sessions;

/// <summary>How long people see what happens. The engine itself never waits, so without a pace a whole game of bots takes a moment.</summary>
/// <param name="BotDecision">How long a bot pretends to think.</param>
/// <param name="Event">How long the result of each event stays on the screen before the next one.</param>
public sealed record GamePace(TimeSpan BotDecision, TimeSpan Event)
{
    public static GamePace Instant { get; } = new(TimeSpan.Zero, TimeSpan.Zero);
}
