namespace Foundry.Domain.Design;

/// <summary>A part of a regular expression the pattern generator does not read.</summary>
internal sealed class UnsupportedPatternException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "UnsupportedPattern";
}
