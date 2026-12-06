using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The team's step patterns a workflow reads, in file order: at most <see cref="Most"/>, each at most
/// <see cref="Longest"/> characters and <see cref="MostParameters"/> parameters; the others are counted unread.
/// </summary>
public sealed record StepPatterns(ValueList<ScenarioMappings.PatternMapping> Patterns, int Unread)
{
    internal const int Most = 200;
    internal const int Longest = 200;
    internal const int MostParameters = 6;

    /// <summary>The patterns within bounds, the others counted.</summary>
    public static StepPatterns Of(IReadOnlyList<ScenarioMappings.PatternMapping> mappings)
    {
        var readable = mappings.Take(Most).Where(Readable).ToList();
        return new StepPatterns(readable.ToValueList(), mappings.Count - readable.Count);
    }

    private static bool Readable(ScenarioMappings.PatternMapping mapping) =>
        mapping.Pattern.Expression.Length <= Longest && mapping.Pattern.ParameterCount() <= MostParameters;

    /// <summary>The first pattern that matches the whole step, its captures with it.</summary>
    internal PatternMatch Match(string step)
    {
        var abandoned = 0;
        var found = false;
        MatchedStep? matched = null;
        foreach (var attempt in Patterns.TakeWhile(_ => !found).Select(mapping => Attempt(mapping, step)))
        {
            found = attempt.Matched is not null;
            matched = attempt.Matched;
            abandoned += attempt.Abandoned ? 1 : 0;
        }

        return new PatternMatch(matched, abandoned);
    }

    private static (MatchedStep? Matched, bool Abandoned) Attempt(ScenarioMappings.PatternMapping mapping, string step)
    {
        try
        {
            var captures = mapping.Pattern.Match(new BoundedText(step));
            return (captures is null ? null : new MatchedStep(mapping.Operation, captures), false);
        }
        catch (PatternBudgetSpentException)
        {
            return (null, true);
        }
    }
}
