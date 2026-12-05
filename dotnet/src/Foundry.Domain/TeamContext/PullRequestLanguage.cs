namespace Foundry.Domain.TeamContext;

/// <summary>
/// The language of a team's pull requests: <c>fr</c> or <c>en</c> (PRD §11 Languages); <c>en</c> when the configuration
/// names none. The Java <c>PrLanguage</c>: the domain names use no abbreviation.
/// </summary>
public sealed record PullRequestLanguage
{
    private static readonly string[] Supported = ["fr", "en"];

    public PullRequestLanguage(string code)
    {
        Code = Supported.Contains(code) ? code : throw new PullRequestLanguageNotSupportedException(code);
    }

    /// <summary>The language code: <c>fr</c> or <c>en</c>.</summary>
    public string Code { get; }

    /// <summary>The language a configuration names, or the default when it names none.</summary>
    public static PullRequestLanguage Configured(string? code) => new(code ?? "en");
}
