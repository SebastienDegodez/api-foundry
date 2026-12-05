using Foundry.Domain.SharedKernel;

namespace Foundry.Cli;

/// <summary>
/// The environment variables the command line reads: the person's language (<c>LANG</c>) and the defaults of its options
/// (<c>FOUNDRY_*</c>, the names the server reads).
/// </summary>
internal sealed class CliEnvironment(IReadOnlyDictionary<string, string> variables)
{
    /// <summary>The option's value when given, else the variable's, if set.</summary>
    public string? Value(string? option, string variable) =>
        option ?? variables.GetValueOrDefault(variable);

    /// <summary>The person's language: <c>--language</c> when given, else the one of <c>LANG</c> (<c>fr_FR.UTF-8</c>), English otherwise.</summary>
    public Language Language(string? option) =>
        Domain.SharedKernel.Language.PreferredAmong(Value(option, "LANG") is { } locale ? [Tag(locale)] : []);

    private static string Tag(string locale) => locale.Split('.', 2)[0].Replace('_', '-');
}
