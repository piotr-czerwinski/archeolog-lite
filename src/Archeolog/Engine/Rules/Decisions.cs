using System.Text.Json.Serialization;
using Archeolog.Engine.Model;

namespace Archeolog.Engine.Rules;

/// <summary>One possible answer to a decision. Options are records, so two options with the same content are equal.</summary>
[JsonDerivedType(typeof(StepOption), nameof(StepOption))]
[JsonDerivedType(typeof(ScanOption), nameof(ScanOption))]
public abstract record DecisionOption;

public sealed record StepOption(TileId To) : DecisionOption;
public sealed record ScanOption : DecisionOption;

/// <summary>A question to a player, together with every allowed answer.</summary>
/// <param name="Id">Grows with every decision, so an answer to an old question can be recognised.</param>
public sealed record Decision(int Id, int PlayerId, IReadOnlyList<DecisionOption> Options)
{
    public bool HasOption(int index) => index >= 0 && index < Options.Count;

    /// <returns>The answer that chooses this option, or null when it is not allowed now.</returns>
    public Answer? AnswerWith(DecisionOption option)
    {
        for (var i = 0; i < Options.Count; i++)
            if (Options[i] == option)
                return new Answer(Id, i);
        return null;
    }
}

/// <param name="Option">Index in <see cref="Decision.Options"/>.</param>
public readonly record struct Answer(int DecisionId, int Option);
