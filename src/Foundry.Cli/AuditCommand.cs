using Foundry.Application.Design;
using Foundry.Application.ContractAudits;
using Foundry.Application.ImportedApis;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry audit</c>: audits a contract with the same rules as the Audit screen, prints each finding with its rule and
/// place, and writes the SARIF report a code review tool reads (E1.9, E1.19, E1.6). Exits <see cref="ExitCode.ErrorFound"/>
/// when a finding is an error, <see cref="ExitCode.Valid"/> otherwise. With <c>--team-space</c> it audits with the rules that team wrote
/// (E1.18), else with « foundry v1 ». The report is in English: it is an artefact
/// (§11 Langues). It translates options into the use case's input and holds no business rule.
/// </summary>
internal sealed class AuditCommand(TextWriter output, CliEnvironment environment, string workingDirectory, CommandModel model, ArgumentScan scan) : ICommandRun
{
    /// <summary>The words of this command, in the person's language.</summary>
    public MessageBundle Messages => MessageBundle.ForCommandLine(environment.Language(scan.Value(model.AuditLanguage)));

    /// <summary>The Ctrl+C token reaches the read of the contract in Microcks; the audit is synchronous until its own leaf.</summary>
    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        var contract = scan.Value(model.Contract)!;
        var sarif = scan.Value(model.Sarif);
        var microcks = new MicrocksOptions(scan.Value(model.MicrocksUrl), scan.Value(model.MicrocksClientId), scan.Value(model.MicrocksClientSecretFile), scan.Value(model.MicrocksTokenUrl));
        var connection = MicrocksConnection.Of(environment, microcks);
        var ruleset = await RulesetAsync(cancellation);
        var document = await ContractSources.Of(contract, workingDirectory, () => new RetrieveImportedContractUseCase(connection.Contracts())).ReadAsync(cancellation);
        var audit = new AuditContractUseCase(ContractAuditsModule.Outlines(), ruleset).Audit(Origin(contract, document), document.Content);
        var messages = Messages;
        foreach (var line in ContractAuditsModule.ConsoleLines(messages, audit))
        {
            await output.WriteAsync(line + "\n");
        }

        if (sarif is not null)
        {
            await ContractAuditsModule.WriteReportAsync(workingDirectory, sarif, ContractAuditsModule.SarifOfCommandLine(Domain.SharedKernel.Language.English, audit), cancellation);
            await output.WriteAsync(messages.Text("report.written", ContractAuditsModule.Displayed(sarif)) + "\n");
        }
        return audit.Report.Findings.Errors() > 0 ? ExitCode.ErrorFound : ExitCode.Valid;
    }

    /// <summary>
    /// The ruleset of the team space whose folder is given. A blank path (an unset variable of the pipeline) or a folder without
    /// <c>.foundry/</c> is a usage error: neither must leave the pipeline green under « foundry v1 ».
    /// </summary>
    private async Task<Ruleset> RulesetAsync(CancellationToken cancellation)
    {
        if (scan.Value(model.AuditTeamSpace) is not { } given)
        {
            return Ruleset.Foundry();
        }
        if (string.IsNullOrWhiteSpace(given) || !Directory.Exists(Path.Combine(Path.GetFullPath(given, workingDirectory), ".foundry")))
        {
            throw new UsageRefusedException("usage.team-space-missing", given);
        }
        var folder = TeamSpaceFolder.Of(given, workingDirectory);
        return await ContractAuditsModule.RulesetOfAsync(folder.Directory, folder.TeamSpace, cancellation);
    }

    /// <summary>A file is located by its path relative to the working directory, the way a pipeline's checkout names it, or by its <c>file:</c> URI outside it.</summary>
    private ContractOrigin Origin(string contract, ContractDocument document) =>
        contract.StartsWith("microcks:", StringComparison.Ordinal)
            ? new ContractOrigin(SourceKind.Microcks, document.Name)
            : new ContractOrigin(SourceKind.File, ContractAuditsModule.LocationOf(contract, workingDirectory));
}
