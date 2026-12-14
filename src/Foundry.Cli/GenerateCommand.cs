using Foundry.Application.Proposal;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Microcks;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry generate</c>: generates the examples of a contract with the same use cases as the web page, runs the checks of
/// E1.10, prints the coverage per operation and writes the checked files; its exit code reflects only the validity of the
/// artefacts (E1.6): <see cref="ExitCode.Valid"/> when no check failed, <see cref="ExitCode.CheckFailed"/> when one did and
/// nothing is written. It translates options into use case inputs and holds no business rule.
/// </summary>
internal sealed class GenerateCommand(TextWriter output, TextWriter errors, CliEnvironment environment, string workingDirectory, CommandModel model, ArgumentScan scan) : ICommandRun
{
    private const string DefaultReviewPage = "http://localhost:8080/";

    /// <summary>The words of this command, in the person's language: <c>--language</c>, else <c>LANG</c>.</summary>
    public MessageBundle Messages => MessageBundle.ForCommandLine(environment.Language(scan.Value(model.AuditLanguage)));

    /// <summary>The use cases this command calls are synchronous until their own leaves: there is no async call for the token to reach.</summary>
    public Task<int> RunAsync(CancellationToken cancellation) => Task.FromResult(Run());

    private int Run()
    {
        // The addresses and the team space are checked before the contract is read, then the techniques.
        var reviewPage = new ReviewPage(Address("--review-page-url", environment.Value(scan.Value(model.ReviewPageUrl), "FOUNDRY_REVIEW_PAGE_URL") ?? DefaultReviewPage));
        var microcks = new MicrocksOptions(scan.Value(model.MicrocksUrl), scan.Value(model.MicrocksClientId), scan.Value(model.MicrocksClientSecretFile), scan.Value(model.MicrocksTokenUrl));
        var connection = MicrocksConnection.Of(environment, microcks);
        var folder = TeamSpaceFolder.Of(scan.Value(model.TeamSpace) ?? ".", workingDirectory);
        var techniques = scan.Values(model.Technique).Select(Technique.WithText).ToList();
        var format = Enum.Parse<OutputFormat>(scan.Value(model.Out) ?? "files", ignoreCase: true);
        var document = ContractSources.Of(scan.Value(model.Contract)!, new ContractFiles(workingDirectory), () => new RetrieveImportedContractUseCase(connection.Contracts())).Read();

        var pipeline = new GenerationPipeline(folder, reviewPage);
        var result = pipeline.Run(document, techniques);
        var report = new PipelineReport(Messages, output, errors);
        report.Print(result);
        return result.Export is { } export
            ? report.Written(new DeliveryFiles(Path.GetFullPath(scan.Value(model.OutputDirectory) ?? ".", workingDirectory)).Write(format, export))
            : report.NotWritten(result.Verdict);
    }

    private static Uri Address(string option, string value) =>
        HttpAddresses.Of(value) ?? throw new UsageRefusedException("usage.address", option, value);
}
