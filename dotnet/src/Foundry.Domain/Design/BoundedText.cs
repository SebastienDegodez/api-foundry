namespace Foundry.Domain.Design;

/// <summary>
/// A step's text read by a regular expression within a budget of character reads: past it, the match is abandoned
/// (<see cref="PatternBudgetSpentException"/>), so that a hostile pattern or step never backtracks for long.
/// </summary>
/// <remarks>
/// .NET gives a regular expression no character source to count, so <see cref="StepPattern"/> bounds the match by
/// <see cref="Timeout"/> where Java counts <see cref="Budget"/> reads; <see cref="CharAt"/> keeps the Java count.
/// </remarks>
internal sealed class BoundedText
{
    internal const int Budget = 20_000;

    /// <summary>The time a match may take, standing for the budget of character reads.</summary>
    internal static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(250);

    private readonly string text;
    private int reads;

    internal BoundedText(string text) => this.text = text;

    internal int Length => text.Length;

    internal char CharAt(int index)
    {
        reads++;
        return reads > Budget ? throw new PatternBudgetSpentException() : text[index];
    }

    internal string SubSequence(int start, int end) => text[start..end];

    public override string ToString() => text;
}
