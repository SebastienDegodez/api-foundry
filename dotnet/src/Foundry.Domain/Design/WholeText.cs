namespace Foundry.Domain.Design;

/// <summary>A step's text read without a budget, as Java's <c>String</c> is.</summary>
internal sealed class WholeText(string text) : IStepText
{
    public int Length => text.Length;

    public char CharAt(int index) => text[index];

    public string SubSequence(int start, int end) => text[start..end];

    public override string ToString() => text;
}
