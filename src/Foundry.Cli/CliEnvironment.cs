using Foundry.Domain.SharedKernel;

namespace Foundry.Cli;

/// <summary>
/// The environment variables the command line reads: the person's language (<c>LANG</c>) and the defaults of its options
/// (<c>FOUNDRY_*</c>, the names the server reads); and the version of the command line that runs.
/// </summary>
internal sealed class CliEnvironment(IReadOnlyDictionary<string, string> variables)
{
    private static readonly string[] Locales = ["LC_ALL", "LANG"];

    /// <summary>The version of the build that runs (<c>1.0.0+&lt;commit&gt;</c>), as <c>--version</c> prints it.</summary>
    public string Version { get; init; } = "unknown";

    /// <summary>The option's value when given, else the variable's, if set.</summary>
    public string? Value(string? option, string variable) =>
        option ?? variables.GetValueOrDefault(variable);

    /// <summary>The person's language: <c>--language</c> when given, else the one of <c>LANG</c> (<c>fr_FR.UTF-8</c>), English otherwise.</summary>
    public Language Language(string? option) =>
        Domain.SharedKernel.Language.PreferredAmong(Value(option, "LANG") is { } locale ? [Tag(locale)] : []);

    /// <summary>
    /// The language of the usage help: the one of the locale, <c>LC_ALL</c> before <c>LANG</c>
    /// (an empty variable is unset), English otherwise; never the <c>--language</c> option, which is the report's.
    /// </summary>
    public Language HelpLanguage() =>
        Domain.SharedKernel.Language.PreferredAmong(
            Locales.Select(name => variables.GetValueOrDefault(name)).FirstOrDefault(locale => !string.IsNullOrEmpty(locale)) is { } locale
                ? [Tag(locale)]
                : []);

    private static string Tag(string locale) => locale.Split('.', 2)[0].Replace('_', '-');
}
