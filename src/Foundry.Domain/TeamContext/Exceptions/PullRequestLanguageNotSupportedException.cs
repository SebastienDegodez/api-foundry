namespace Foundry.Domain.TeamContext;

/// <summary>
/// Refusal of a configuration whose pull request language is neither <c>fr</c> nor <c>en</c> (PRD §11 Languages); the
/// entry point picks the message.
/// </summary>
public sealed class PullRequestLanguageNotSupportedException(string language) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "PrLanguageNotSupported";

    /// <summary>The language as written.</summary>
    public string Language { get; } = language;
}
