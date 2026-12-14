using Foundry.Application.ContractAudits;
using Foundry.Application.ImportedApis;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Messages;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry audit</c>: audits a contract with the same rules as the Audit screen, prints each finding with its rule and
/// place, and writes the SARIF report a code review tool reads (E1.9, E1.19, E1.6). Exits <see cref="ExitCode.ErrorFound"/>
/// when a finding is an error, <see cref="ExitCode.Valid"/> otherwise. The report is in English: it is an artefact
/// (§11 Langues). It translates options into the use case's input and holds no business rule.
/// </summary>
internal sealed class AuditCommand(TextWriter output, CliEnvironment environment, string workingDirectory, CommandModel model, ArgumentScan scan) : ICommandRun
{
    /// <summary>The words of this command, in the person's language.</summary>
    public MessageBundle Messages => MessageBundle.ForCommandLine(environment.Language(scan.Value(model.AuditLanguage)));

    /// <summary>The use cases this command calls are synchronous until their own leaves: there is no async call for the token to reach.</summary>
    public Task<int> RunAsync(CancellationToken cancellation) => Task.FromResult(Run());

    private int Run()
    {
        var contract = scan.Value(model.Contract)!;
        var sarif = scan.Value(model.Sarif);
        var microcks = new MicrocksOptions(scan.Value(model.MicrocksUrl), scan.Value(model.MicrocksClientId), scan.Value(model.MicrocksClientSecretFile), scan.Value(model.MicrocksTokenUrl));
        var files = new ContractFiles(workingDirectory);
        var connection = MicrocksConnection.Of(environment, microcks);
        var document = ContractSources.Of(contract, files, () => new RetrieveImportedContractUseCase(connection.Contracts())).Read();
        var audit = new AuditContractUseCase(new YamlContractOutlines(), Ruleset.Foundry()).Audit(Origin(contract, document), document.Content);
        var messages = Messages;
        new AuditConsoleReport(messages).Lines(audit).ToList().ForEach(line => output.Write(line + "\n"));
        if (sarif is not null)
        {
            files.Write(sarif, new SarifReport(new MessageRuleWording(MessageBundle.ForCommandLine(Domain.SharedKernel.Language.English))).Write(audit));
            output.Write(messages.Text("report.written", ContractFiles.Displayed(sarif)) + "\n");
        }
        return audit.Report.Findings.Errors() > 0 ? ExitCode.ErrorFound : ExitCode.Valid;
    }

    /// <summary>A file is located by its path relative to the working directory, the way a pipeline's checkout names it, or by its <c>file:</c> URI outside it.</summary>
    private ContractOrigin Origin(string contract, ContractDocument document) =>
        contract.StartsWith("microcks:", StringComparison.Ordinal)
            ? new ContractOrigin(SourceKind.Microcks, document.Name)
            : new ContractOrigin(SourceKind.File, ArtifactLocation.Of(contract, workingDirectory));
}
