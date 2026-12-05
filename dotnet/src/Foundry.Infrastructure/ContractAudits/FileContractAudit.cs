using System.Text;
using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Messages;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// <c>foundry audit --contract file</c>: audits a contract file with the same rules as the Audit screen, prints each finding
/// with its rule and place, and writes the SARIF report a code review tool reads (E1.9, E1.19, E1.6). Exits
/// <see cref="ErrorFound"/> when a finding is an error, <see cref="Valid"/> otherwise. The report is in English: it is an
/// artefact (§11 Langues). It translates options into the use case's input and holds no business rule.
/// </summary>
public sealed class FileContractAudit(TextWriter output, string workingDirectory)
{
    /// <summary>The exit code when no finding is an error.</summary>
    public const int Valid = 0;

    /// <summary>The exit code when a finding is an error.</summary>
    public const int ErrorFound = 2;

    /// <summary>Audits the file and, when a SARIF path is given, writes the report there; answers the exit code.</summary>
    public int Run(string contract, string? sarif, Language language)
    {
        var content = File.ReadAllText(Path.GetFullPath(contract, workingDirectory), Encoding.UTF8);
        var origin = new ContractOrigin(SourceKind.File, ArtifactLocation.Of(contract, workingDirectory));
        var audit = new AuditContractUseCase(new YamlContractOutlines(), Ruleset.Foundry()).Audit(origin, content);
        var messages = MessageBundle.ForCommandLine(language);
        new AuditConsoleReport(messages).Lines(audit).ToList().ForEach(line => output.Write(line + "\n"));
        if (sarif is not null)
        {
            File.WriteAllText(Path.GetFullPath(sarif, workingDirectory), Sarif(audit), new UTF8Encoding(false));
            output.Write(messages.Text("report.written", sarif) + "\n");
        }
        return audit.Report.Findings.Errors() > 0 ? ErrorFound : Valid;
    }

    private static string Sarif(ContractAudit audit) =>
        new SarifReport(new MessageRuleWording(MessageBundle.ForCommandLine(Language.English))).Write(audit);
}
