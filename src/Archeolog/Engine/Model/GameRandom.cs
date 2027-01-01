namespace Archeolog.Engine.Model;

// A saved game is a seed and a list of choices, so the same seed must give the same numbers forever. System.Random does not promise that
// between versions of .NET, and this class does, because its whole code is here.
/// <summary>Random numbers that depend only on the seed (the published algorithm mulberry32).</summary>
public sealed class GameRandom(int seed)
{
    private uint _state = unchecked((uint)seed);

    public int Next(int exclusiveMax) => (int)(NextDouble() * exclusiveMax);

    public T Pick<T>(IReadOnlyList<T> items) => items[Next(items.Count)];

    public T[] Shuffled<T>(IEnumerable<T> items)
    {
        T[] result = [.. items];
        for (var i = result.Length - 1; i > 0; i--)
        {
            // Fisher-Yates shuffle: every order is equally likely
            var j = Next(i + 1);
            (result[i], result[j]) = (result[j], result[i]);
        }
        return result;
    }

    private double NextDouble()
    {
        unchecked
        {
            // The constants belong to the algorithm. Changing any of them would change every saved game.
            _state += 0x6d2b79f5;
            var t = (_state ^ (_state >> 15)) * (1 | _state);
            t = (t + (t ^ (t >> 7)) * (61 | t)) ^ t;
            return (t ^ (t >> 14)) / 4294967296.0;
        }
    }
}
