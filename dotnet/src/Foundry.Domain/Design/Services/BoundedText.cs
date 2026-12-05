namespace Foundry.Domain.Design;

/// <summary>
/// A step's text read by a regular expression within a budget of character reads: past it, the match is abandoned
/// (<see cref="PatternBudgetSpentException"/>), so that a hostile pattern or step never backtracks for long.
/// </summary>
/// <remarks>
/// .NET's <c>Regex</c> reads no <c>CharSequence</c>: <see cref="StepPattern"/> matches with <see cref="StepMatcher"/>,
/// which reads every character through <see cref="CharAt"/> in the order and number <c>java.util.regex</c> does.
/// </remarks>
internal sealed class BoundedText : IStepText
{
    internal const int Budget = 20_000;

    private readonly string text;
    private int reads;

    internal BoundedText(string text) => this.text = text;

    public int Length => text.Length;

    /// <summary>The characters read so far, the one past the budget included.</summary>
    internal int Reads => reads;

    public char CharAt(int index)
    {
        reads++;
        return reads > Budget ? throw new PatternBudgetSpentException() : text[index];
    }

    public string SubSequence(int start, int end) => text[start..end];

    public override string ToString() => text;
}
