namespace Foundry.Domain.SharedKernel;

/// <summary>
/// A pattern Java's <c>Pattern.compile</c> refuses, or that has no .NET translation: the user's text is not a pattern
/// the product reads.
/// </summary>
internal sealed class PatternSyntaxException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "PatternSyntax";
}
