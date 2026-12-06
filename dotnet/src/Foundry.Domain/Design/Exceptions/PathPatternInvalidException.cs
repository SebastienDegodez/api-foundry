namespace Foundry.Domain.Design;

/// <summary>
/// Refusal of a text that is not a path pattern: a <c>/</c> first, each parameter written <c>{name}</c>, its name valid
/// and used once (E2.12). Names the text refused.
/// </summary>
public sealed class PathPatternInvalidException(string text) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "PathPatternInvalid";

    public string Text { get; } = text;
}
