using Foundry.Application.ContractAudits;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry audit --contract file [--sarif file] [--language fr|en]</c> (E1.9, E1.19): translates the options into the
/// audit of a contract file and holds no business rule. Exits 0 without error finding, 2 with one or when the options or
/// the contract are not usable. Reading a contract from Microcks arrives with the CLI epic.
/// </summary>
internal static class AuditCommand
{
    private const string Usage = "Usage: foundry audit --contract <file> [--sarif <file>] [--language fr|en]";

    public static int Run(IReadOnlyList<string> options, TextWriter output, TextWriter error, string workingDirectory)
    {
        var contract = Option(options, "--contract");
        if (contract is null)
        {
            error.WriteLine(Usage);
            return 2;
        }
        try
        {
            return new FileContractAudit(output, workingDirectory).Run(contract, Option(options, "--sarif"), LanguageOf(options));
        }
        catch (ContractNotReadableException refused)
        {
            error.WriteLine(contract + ": " + refused.Reason);
            return 2;
        }
        catch (IOException unreadable)
        {
            error.WriteLine(contract + ": " + unreadable.Message);
            return 2;
        }
    }

    private static string? Option(IReadOnlyList<string> options, string name)
    {
        var at = options.ToList().IndexOf(name);
        return at >= 0 && at + 1 < options.Count ? options[at + 1] : null;
    }

    /// <summary><c>--language</c> when given, else the language of <c>LANG</c> (<c>fr_FR.UTF-8</c>), English otherwise.</summary>
    private static Language LanguageOf(IReadOnlyList<string> options)
    {
        var tag = Option(options, "--language") ?? Option(options, "--lang") ?? Environment.GetEnvironmentVariable("LANG") ?? string.Empty;
        return Language.PreferredAmong([tag.Replace('_', '-')]);
    }
}
