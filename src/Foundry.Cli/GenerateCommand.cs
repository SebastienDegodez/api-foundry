using Foundry.Application.Design;
using Foundry.Application.Proposal;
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

    /// <summary>The Ctrl+C token reaches the read of the contract in Microcks and the pipeline.</summary>
    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        // The addresses and the team space are checked before the contract is read, then the techniques.
        var reviewPage = new ReviewPage(Address("--review-page-url", environment.Value(scan.Value(model.ReviewPageUrl), "FOUNDRY_REVIEW_PAGE_URL") ?? DefaultReviewPage));
        var microcks = new MicrocksOptions(scan.Value(model.MicrocksUrl), scan.Value(model.MicrocksClientId), scan.Value(model.MicrocksClientSecretFile), scan.Value(model.MicrocksTokenUrl));
        var connection = MicrocksConnection.Of(environment, microcks);
        var folder = TeamSpaceFolder.Of(scan.Value(model.TeamSpace) ?? ".", workingDirectory);
        var techniques = scan.Values(model.Technique).Select(Technique.WithText).ToList();
        var format = Enum.Parse<OutputFormat>(scan.Value(model.Out) ?? "files", ignoreCase: true);
        var document = await ContractSources.Of(scan.Value(model.Contract)!, new ContractFiles(workingDirectory), () => new RetrieveImportedContractUseCase(connection.Contracts())).ReadAsync(cancellation);

        var outputDirectory = Path.GetFullPath(scan.Value(model.OutputDirectory) ?? ".", workingDirectory);
        var pipeline = new GenerationPipeline(folder, reviewPage, Path.Combine(outputDirectory, ExamplesFileName.Folder));
        var result = await pipeline.RunAsync(document, techniques, cancellation);
        var report = new PipelineReport(Messages, output, errors);
        report.Print(result);
        return result.Export is { } export
            ? report.Written(new DeliveryFiles(outputDirectory).Write(format, export))
            : report.NotWritten(result.Verdict);
    }

    private static Uri Address(string option, string value) =>
        HttpAddresses.Of(value) ?? throw new UsageRefusedException("usage.address", option, value);
}
