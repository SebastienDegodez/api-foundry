using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Design;
using Foundry.Application.PipelineGeneration;
using Foundry.Domain.Design;

namespace Foundry.Cli;

/// <summary>
/// The report of <c>foundry generate --report-json</c>, for a machine (#624, E1.6): what the run did for its API, from the
/// read models the run answered. Its shape is the published schema <c>schemas/generate-report.v1.json</c>
/// (<see cref="Schema"/>), which a new section extends with a new property; the text report does not change.
/// </summary>
internal static class JsonReport
{
    private const string SchemaResource = "Foundry.Cli.generate-report.v1.json";

    /// <summary>What Foundry deduced and a person reviews: a dispatcher's rule, a response not generated (#626).</summary>
    private const string DeducedToReview = "deduced-to-review";

    /// <summary>The JSON schema of the report, as published with the command line.</summary>
    public static string Schema()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(SchemaResource)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    /// <summary>The report of a run: its operations are none when a check failed and nothing was merged.</summary>
    public static GenerateReport Of(GenerationRun run, FoundryBuild build, MergeTargets targets, IReadOnlyList<string> written, ExamplesMergeViewModel? merge)
    {
        var result = run.Result;
        return new GenerateReport(
            1,
            build,
            new ApiReport(result.Overview.ApiName, result.Overview.ApiVersion),
            targets.MergeInto,
            written,
            [.. (merge?.Operations ?? []).Select(operation => Operation(operation, result.Dispatchers.For(operation.Operation)))],
            [.. result.Notes.Notes.Select(note => new ValueReport(note.Item.Operation.Value, note.Item.ItemName.Value, note.Path, note.Reason))],
            [.. result.UndeclaredErrors.Select(error => new UndeclaredErrorReport(error.Operation, error.Status))],
            [.. result.Verdict.Checks.Select(check => new CheckReport(
                check.Check,
                check.Outcome,
                [.. check.Findings.Select(finding => new FindingReport(finding.Reason, finding.Path, finding.Detail))]))])
        {
            MetadataInto = targets.MetadataInto,
        };
    }

    /// <summary>One operation: its examples, and what the generation did with its dispatcher (#626), each rule deduced, to review.</summary>
    private static OperationReport Operation(OperationMergeViewModel operation, OperationDispatchersViewModel dispatchers) =>
        new(
            operation.Operation,
            operation.DeclaredStatuses,
            operation.Existing,
            operation.New,
            [.. operation.Skipped.Select(skipped => new SkippedExampleReport(skipped.Name, "already-named", skipped.File))])
        {
            Dispatcher = dispatchers.Written is { } deduced ? new DispatcherReport(deduced.Dispatcher, deduced.Rule, DeducedToReview) : null,
            KeptDispatcher = dispatchers.Kept is { } kept ? new KeptDispatcherReport(kept.File) : null,
            UnreachableExamples = [.. dispatchers.Unreachable.Select(example => new UnreachableExampleReport(example.Example, example.Reached))],
            NotGenerated = [.. dispatchers.NotGenerated.Select(error => new NotGeneratedReport(error.Status, error.Reason, DeducedToReview))],
        };

    /// <summary>The report as indented JSON, ending with a line break.</summary>
    public static string Text(GenerateReport report) => JsonSerializer.Serialize(report, JsonReportContext.Default.GenerateReport) + "\n";
}

/// <summary>The foundry that ran: its version, the commit it was built from and the techniques it ran.</summary>
internal sealed record FoundryBuild(string Version, string Commit, IReadOnlyList<string> Techniques)
{
    private const string Unknown = "unknown";

    /// <summary>The build of this version (<c>1.0.0+&lt;commit&gt;</c>), running these techniques, the standard ones when none is asked.</summary>
    public static FoundryBuild Of(string version, IReadOnlyList<Technique> techniques)
    {
        var plus = version.IndexOf('+', StringComparison.Ordinal);
        var ran = techniques.Count == 0 ? Technique.Standard() : techniques;
        return new FoundryBuild(version, plus < 0 ? Unknown : version[(plus + 1)..], [.. ran.Select(technique => technique.Text)]);
    }
}

internal sealed record GenerateReport(
    int SchemaVersion,
    FoundryBuild Foundry,
    ApiReport Api,
    string? MergeInto,
    IReadOnlyList<string> Written,
    IReadOnlyList<OperationReport> Operations,
    IReadOnlyList<ValueReport> Values,
    IReadOnlyList<UndeclaredErrorReport> UndeclaredErrors,
    IReadOnlyList<CheckReport> Checks)
{
    /// <summary>The API's APIMetadata file the new dispatchers are merged into, as a full path; none without <c>--merge-into</c> (#626).</summary>
    public string? MetadataInto { get; init; }
}

/// <summary>The API's files of <c>--merge-into</c>: its examples file and the APIMetadata file beside it; none without the option.</summary>
internal sealed record MergeTargets(string? MergeInto, string? MetadataInto);

internal sealed record ApiReport(string Name, string Version);

internal sealed record OperationReport(string Key, IReadOnlyList<string> DeclaredStatuses, IReadOnlyList<string> ExistingExamples, IReadOnlyList<string> NewExamples, IReadOnlyList<SkippedExampleReport> SkippedExamples)
{
    /// <summary>The dispatcher deduced for the operation, to review; none when Microcks infers it, or a file of the API already fixes it.</summary>
    public DispatcherReport? Dispatcher { get; init; }

    /// <summary>The dispatcher a file of the API already fixes, kept; none otherwise.</summary>
    public KeptDispatcherReport? KeptDispatcher { get; init; }

    public IReadOnlyList<UnreachableExampleReport> UnreachableExamples { get; init; } = [];

    public IReadOnlyList<NotGeneratedReport> NotGenerated { get; init; } = [];
}

internal sealed record DispatcherReport(string Kind, IReadOnlyList<string> Rule, string Review);

internal sealed record KeptDispatcherReport(string File);

internal sealed record UnreachableExampleReport(string Name, string Reached);

internal sealed record NotGeneratedReport(string Status, string Reason, string Review);

internal sealed record SkippedExampleReport(string Name, string Reason, string File);

internal sealed record ValueReport(string Operation, string Example, string Path, string Reason);

internal sealed record UndeclaredErrorReport(string Operation, string Status);

internal sealed record CheckReport(string Check, string Outcome, IReadOnlyList<FindingReport> Findings);

internal sealed record FindingReport(string Reason, string Path, string Detail);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, WriteIndented = true)]
[JsonSerializable(typeof(GenerateReport))]
internal sealed partial class JsonReportContext : JsonSerializerContext;
