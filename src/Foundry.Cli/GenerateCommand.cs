using Foundry.Application.Design;
using Foundry.Application.PipelineGeneration;
using Foundry.Application.Proposal;
using Foundry.Domain.Design;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Microcks;

namespace Foundry.Cli;

/// <summary>
/// <c>foundry generate</c>: generates the examples of a contract with the same use cases as the web page, runs the checks of
/// E1.10, prints the coverage per operation and writes the checked files; its exit code reflects only the validity of the
/// artefacts (E1.6): <see cref="ExitCode.Valid"/> when no check failed, <see cref="ExitCode.CheckFailed"/> when one did and
/// nothing is written. With <c>--merge-into</c>, the new examples are added to the API's examples file instead, nothing of
/// it overwritten, and <see cref="ExitCode.NothingNew"/> says that none was new; <c>--report-json</c> writes the report for
/// a machine, <c>--report-schema</c> prints its schema (#624). It translates options into use case inputs and holds no
/// business rule.
/// </summary>
internal sealed class GenerateCommand(TextWriter output, TextWriter errors, CliEnvironment environment, string workingDirectory, CommandModel model, ArgumentScan scan) : ICommandRun
{
    private const string DefaultReviewPage = "http://localhost:8080/";

    /// <summary>The words of this command, in the person's language: <c>--language</c>, else <c>LANG</c>.</summary>
    public MessageBundle Messages => MessageBundle.ForCommandLine(environment.Language(scan.Value(model.AuditLanguage)));

    /// <summary>The Ctrl+C token reaches the read of the contract in Microcks and the pipeline.</summary>
    public async Task<int> RunAsync(CancellationToken cancellation)
    {
        if (scan.Flag(model.ReportSchema))
        {
            await output.WriteAsync(JsonReport.Schema());
            return ExitCode.Valid;
        }

        // The addresses and the team space are checked before the contract is read, then the techniques.
        var reviewPage = new ReviewPage(Address("--review-page-url", environment.Value(scan.Value(model.ReviewPageUrl), "FOUNDRY_REVIEW_PAGE_URL") ?? DefaultReviewPage));
        var microcks = new MicrocksOptions(scan.Value(model.MicrocksUrl), scan.Value(model.MicrocksClientId), scan.Value(model.MicrocksClientSecretFile), scan.Value(model.MicrocksTokenUrl));
        var connection = MicrocksConnection.Of(environment, microcks);
        var folder = TeamSpaceFolder.Of(scan.Value(model.TeamSpace) ?? ".", workingDirectory);
        var techniques = scan.Values(model.Technique).Select(Technique.WithText).ToList();
        var format = Enum.Parse<OutputFormat>(scan.Value(model.Out) ?? "files", ignoreCase: true);
        var mergeInto = Full(scan.Value(model.MergeInto));
        var reportJson = Full(scan.Value(model.ReportJson));
        if (mergeInto is not null && format == OutputFormat.Zip)
        {
            throw new UsageRefusedException("usage.merge-into-zip");
        }
        var document = await ContractSources.Of(scan.Value(model.Contract)!, workingDirectory, () => new RetrieveImportedContractUseCase(connection.Contracts())).ReadAsync(cancellation);

        var apiFolder = Path.GetDirectoryName(mergeInto) ?? Path.Combine(OutputDirectory(), ExamplesFileName.Folder);
        var pipeline = new GenerationPipeline(folder, reviewPage, apiFolder);
        var run = await pipeline.RunAsync(document, techniques, cancellation);
        var report = new PipelineReport(Messages, output, errors);
        report.Print(run.Result);
        var merge = run.ExamplesFile() is { } examples && (mergeInto ?? reportJson) is not null
            ? await pipeline.PlanMergeAsync(run, examples, mergeInto, cancellation)
            : null;
        var metadata = format == OutputFormat.Files && run.MetadataFile() is { } proposed
            ? await MetadataDelivery.PlanAsync(pipeline, proposed, Path.Combine(apiFolder, MetadataDelivery.Name(mergeInto, proposed)), cancellation)
            : null;
        var (exitCode, written) = Deliver(run, report, format, mergeInto, merge, metadata);
        if (reportJson is not null)
        {
            DeliveryFiles.Save(reportJson, JsonReport.Text(JsonReport.Of(run, FoundryBuild.Of(environment.Version, techniques), new MergeTargets(mergeInto, mergeInto is null ? null : metadata?.Into), written, merge)));
        }
        return exitCode;
    }

    /// <summary>
    /// Writes what the run delivers: the checked files, the APIMetadata file merged into the API's own; or, with
    /// <c>--merge-into</c>, the new examples and the new dispatchers merged into the API's files, nothing of them overwritten,
    /// and <see cref="ExitCode.NothingNew"/> when neither file gets anything new.
    /// </summary>
    private (int ExitCode, IReadOnlyList<string> Written) Deliver(
        GenerationRun run, PipelineReport report, OutputFormat format, string? mergeInto, ExamplesMergeViewModel? merge, MetadataDelivery? metadata)
    {
        if (run.Result.Export is not { } export)
        {
            return (report.NotWritten(run.Result.Verdict), []);
        }
        if (mergeInto is null)
        {
            var files = new DeliveryFiles(OutputDirectory()).Write(format, metadata?.Merged(export) ?? export);
            return (report.Written(files), files);
        }
        IReadOnlyList<(string File, string? Text)> targets = [(mergeInto, merge?.Merged), .. metadata is null ? [] : new[] { (metadata.Into, metadata.Merge.Merged) }];
        var written = targets.Where(target => target.Text is not null).Select(target => DeliveryFiles.Save(target.File, target.Text!)).ToList();
        return (report.Merged(written, [.. targets.Where(target => target.Text is null).Select(target => target.File)]), written);
    }

    private string OutputDirectory() => Path.GetFullPath(scan.Value(model.OutputDirectory) ?? ".", workingDirectory);

    private string? Full(string? path) => path is null ? null : Path.GetFullPath(path, workingDirectory);

    private static Uri Address(string option, string value) =>
        DesignModule.HttpAddressOf(value) ?? throw new UsageRefusedException("usage.address", option, value);
}
