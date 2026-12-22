using System.Text.Json;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// What the compiler reported in one compilation of the copy of the repository (FR-505): for each project, its files and its
/// report in the SARIF format, which <c>Foundry.Migration.targets</c> asks for. The places are given from the folder the
/// command runs in, <paramref name="folder"/>; what is reported of the client itself or of a file a build writes is left out.
/// </summary>
internal sealed class CompilerObservations(string observations, string folder, string client, string witness)
{
    private const string WitnessRule = "CS0219";

    private readonly IReadOnlyList<Observation> read = [.. Directory.EnumerateFiles(observations, "*.txt").Order(StringComparer.Ordinal)
        .Where(file => File.Exists(Path.ChangeExtension(file, ".sarif")))
        .Select(file => Read(file, Path.ChangeExtension(file, ".sarif")))];

    /// <summary>Whether a project compiled the client: without one, no refusal of the compiler says anything of the calls.</summary>
    public bool HoldTheClient() => read.Any(observation => observation.Files.Any(file => MigrationWorkspace.IsIn(file, client)));

    /// <summary>What the compiler refuses, and which of these projects it did not read to the end, or at all.</summary>
    public CompilerRun Run(IEnumerable<string> projects) => new(
        read.SelectMany(observation => observation.Reports).Where(IsOfTheConsumer).Select(Finding).Distinct().ToValueList(),
        projects.Where(project => !IsRead(project)).Select(PathOf).ToValueList());

    private bool IsRead(string project)
    {
        var own = read.Where(observation => observation.Project == project).ToList();
        return own.Count > 0 && own.TrueForAll(observation => observation.Reports.Any(report => report.Rule == WitnessRule && report.File == witness));
    }

    private bool IsOfTheConsumer(Report report) =>
        report.File != witness && !MigrationWorkspace.IsIn(report.File, client) && !report.File.Split(Path.DirectorySeparatorChar).Contains("obj")
        && (report.Error || report.Message.Contains(KiotaMigration.Absent, StringComparison.Ordinal));

    private CompilerFinding Finding(Report report) => new(new SourceLine(PathOf(report.File), report.Region.Line), new CompilerWords(report.Message, report.Region.Code(report.File)));

    private RepositoryPath PathOf(string file) => new(Path.GetRelativePath(folder, file).Replace('\\', '/'));

    private static Observation Read(string observed, string report)
    {
        var lines = File.ReadAllLines(observed);
        using var sarif = JsonDocument.Parse(File.ReadAllBytes(report).AsMemory().TrimStart("\uFEFF"u8.ToArray()));
        return new Observation(lines[0], lines[1..], [.. sarif.RootElement.GetProperty("runs").EnumerateArray()
            .SelectMany(run => run.GetProperty("results").EnumerateArray())
            .Where(result => result.TryGetProperty("locations", out var places) && places.GetArrayLength() > 0)
            .Select(ReportOf)]);
    }

    private static Report ReportOf(JsonElement result)
    {
        var place = result.GetProperty("locations")[0].GetProperty("physicalLocation");
        var region = place.GetProperty("region");
        return new Report(
            result.GetProperty("ruleId").GetString()!,
            result.TryGetProperty("level", out var level) && level.GetString() == "error",
            result.GetProperty("message").GetProperty("text").GetString() ?? string.Empty,
            FileOf(place.GetProperty("artifactLocation").GetProperty("uri").GetString()!),
            new Region(region.GetProperty("startLine").GetInt32(), region.GetProperty("startColumn").GetInt32(), region.GetProperty("endLine").GetInt32(), region.GetProperty("endColumn").GetInt32()));
    }

    /// <summary>The file of a report: a <c>file:</c> address, or a path a source generator made up, kept as it is.</summary>
    private static string FileOf(string uri) => Uri.TryCreate(uri, UriKind.Absolute, out var address) && address.IsFile ? address.LocalPath : uri;

    private sealed record Observation(string Project, IReadOnlyList<string> Files, IReadOnlyList<Report> Reports);

    private sealed record Report(string Rule, bool Error, string Message, string File, Region Region);

    /// <summary>The piece of code a report is about, by its lines and columns, from 1, the end excluded.</summary>
    private sealed record Region(int Line, int Column, int EndLine, int EndColumn)
    {
        public string Code(string file)
        {
            if (!File.Exists(file))
            {
                return string.Empty;
            }
            var lines = File.ReadLines(file).Skip(Line - 1).Take(EndLine - Line + 1).ToList();
            return string.Join('\n', lines.Select((line, rank) =>
            {
                var end = rank == lines.Count - 1 && Line + rank == EndLine ? Math.Min(EndColumn - 1, line.Length) : line.Length;
                var start = rank == 0 ? Math.Min(Column - 1, end) : 0;
                return line[start..end];
            }));
        }
    }
}
