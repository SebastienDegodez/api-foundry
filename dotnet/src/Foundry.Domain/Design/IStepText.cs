namespace Foundry.Domain.Design;

/// <summary>
/// The text of a step as <see cref="StepPattern"/> reads it, one character at a time, as <c>java.util.regex</c>
/// reads a <c>CharSequence</c>: <see cref="BoundedText"/> counts the reads, <see cref="WholeText"/> does not.
/// </summary>
internal interface IStepText
{
    int Length { get; }

    char CharAt(int index);

    string SubSequence(int start, int end);
}
