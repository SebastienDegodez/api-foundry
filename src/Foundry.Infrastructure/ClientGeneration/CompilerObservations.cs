using System.Globalization;
using System.Text.Json;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// What the compiler reported in one compilation of the copy of the repository (FR-505): for each project and framework, its
/// files and its report in the SARIF format, which <c>Foundry.Migration.targets</c> asks for. The places are given from the
/// folder the command runs in, <paramref name="folder"/>; what is reported of the client itself or of a file a build writes is
/// left out, and so are the files of Foundry, <paramref name="added"/>, whose witness tells that the compiler read a project to
/// the end: it reports a type marked as those gone from the client are. The generator of Foundry (<c>Foundry.MigrationFixes</c>)
/// reports there too, without a place, what the migration guides make of the calls. A report that cannot be read, as a compiler
/// that stops halfway leaves it, tells nothing of its project.
/// </summary>
internal sealed class CompilerObservations(string observations, string folder, string client, string added)
{
    private const string OnAType = "' is ";
    private const string FixRule = "FoundryFix";
    private const string NoValueRule = "FoundryFixNoValue";
    private const string FixesReadRule = "FoundryFixRead";

    private readonly IReadOnlyList<Observation> read = [.. Directory.EnumerateFiles(observations, "*.txt").Order(StringComparer.Ordinal).Where(HasReport)
        .Select(file => Read(file, Path.ChangeExtension(file, ".sarif"))).OfType<Observation>()];

    /// <summary>
    /// Whether each compilation that started left a report that can be read. MSBuild starts a project again when it meets it as
    /// the reference of another, then finds it up to date and does not call the compiler: one without a report is whole when the
    /// same project and framework has one.
    /// </summary>
    public bool AreWhole() => Directory.EnumerateFiles(observations, "*.txt").ToLookup(HasReport) is var started
        && started[true].Count() == read.Count && started[false].Select(BuildFacts.Of).All(again => read.Any(observation => observation.IsOf(again)));

    /// <summary>Whether a project compiled the client: without one, no refusal of the compiler says anything of the calls.</summary>
    public bool HoldTheClient() => read.Any(observation => observation.Files.Any(file => MigrationWorkspace.IsIn(file, client)));

    /// <summary>What the compiler refuses, and which of these projects, or of their frameworks, it did not read to the end, or at all.</summary>
    public CompilerRun Run(IEnumerable<ConsumerProject> projects) => new(
        read.SelectMany(observation => observation.Reports).Where(IsOfTheConsumer).Select(Finding).Distinct().ToValueList(),
        projects.SelectMany(Unread).ToValueList());

    /// <summary>What the compiler only warns of, in the consumer's code.</summary>
    public CompilerWarnings Warnings() => new(read.SelectMany(observation => observation.Reports).Where(report => !report.Error && IsWrittenByTheConsumer(report))
        .Select(report => new CompilerFinding(LineOf(report), new CompilerWords(report.Message, string.Empty))).Distinct());

    /// <summary>
    /// What the guides of these changes make of the calls, each change by its rank in the list. A call without an edit has no fix
    /// its guide applies to; or it was not looked for, when a compiler here did not run the generator, as one older than it.
    /// </summary>
    public FoundEdits Fixes(IReadOnlyList<ClassifiedChange> asked) => new(
        read.SelectMany(observation => observation.Fixes).Select(fix => new FoundEdit(
            CallOf(fix, asked), new CodeEdit(new CodeSpan(Number(fix["start"]), Number(fix["end"])), fix["text"]))).Distinct(),
        new MissingFixes(
            read.SelectMany(observation => observation.WithoutValue).Select(call => CallOf(call, asked)),
            asked.Count == 0 || read.All(observation => observation.LookedForFixes) ? MissingFix.GuideNotApplicable : MissingFix.NotLookedFor));

    /// <summary>The files the compiler was given for this framework of the project; none when it did not compile it.</summary>
    public HashSet<string> FilesOf(ConsumerProject project, string framework) => [.. Of(project, framework).SelectMany(observation => observation.Files)];

    private IEnumerable<UnreadPlace> Unread(ConsumerProject project)
    {
        var unread = project.Frameworks.Where(framework => !IsRead(project, framework)).ToList();
        return unread.Count == project.Frameworks.Count ? [UnreadPlace.Whole(PathOf(project.File))] : unread.Select(framework => new UnreadPlace(PathOf(project.File), framework));
    }

    private bool IsRead(ConsumerProject project, string framework)
    {
        var own = Of(project, framework).ToList();
        return own.Count > 0 && own.TrueForAll(observation => observation.Reports.Any(report => report.Rule == KiotaMigration.Absent && MigrationWorkspace.IsIn(report.File, added)));
    }

    private IEnumerable<Observation> Of(ConsumerProject project, string framework) => read.Where(observation => observation.Project == project.File && observation.Framework == framework);

    private EditedCall CallOf(Dictionary<string, string> found, IReadOnlyList<ClassifiedChange> asked) =>
        new(new SourceLine(PathOf(found["file"]), Number(found["line"])), asked[Number(found["change"])]);

    private bool IsOfTheConsumer(Report report) => IsWrittenByTheConsumer(report) && (report.Error || report.Rule == KiotaMigration.Absent);

    private bool IsWrittenByTheConsumer(Report report) =>
        !MigrationWorkspace.IsIn(report.File, added) && !MigrationWorkspace.IsIn(report.File, client) && !report.File.Split(Path.DirectorySeparatorChar).Contains("obj");

    private SourceLine LineOf(Report report) => new(PathOf(report.File), report.Region.Line);

    private CompilerFinding Finding(Report report) => new(LineOf(report), new CompilerWords(MessageOf(report), report.Region.Code(report.File)));

    /// <summary>What the compiler says; of a type gone from the client, that it is gone rather than that it is experimental.</summary>
    private static string MessageOf(Report report) => report.Rule == KiotaMigration.Absent && report.Message.LastIndexOf(OnAType, StringComparison.Ordinal) is >= 0 and var end
        ? report.Message[..(end + 1)] + " is not in the client of the version aimed at"
        : report.Message;

    private RepositoryPath PathOf(string file) => new(Path.GetRelativePath(folder, file).Replace('\\', '/'));

    private static bool HasReport(string observed) => File.Exists(Path.ChangeExtension(observed, ".sarif"));

    private static Observation? Read(string observed, string report)
    {
        try
        {
            using var sarif = JsonDocument.Parse(File.ReadAllBytes(report).AsMemory().TrimStart("\uFEFF"u8.ToArray()));
            return Read(observed, sarif);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static Observation Read(string observed, JsonDocument sarif)
    {
        var facts = BuildFacts.Of(observed);
        var files = facts.Values("compile");
        var written = files.ToLookup(UriOf);
        var results = sarif.RootElement.GetProperty("runs").EnumerateArray().SelectMany(run => run.GetProperty("results").EnumerateArray()).ToLookup(result => result.GetProperty("ruleId").GetString()!);
        return new Observation(facts.Project, facts.Frameworks.First(), files, [.. results.SelectMany(rule => rule)
            .Where(result => result.TryGetProperty("locations", out var places) && places.GetArrayLength() > 0)
            .Select(result => ReportOf(result, written))])
        {
            Fixes = [.. results[FixRule].Select(FixOf)],
            WithoutValue = [.. results[NoValueRule].Select(FixOf)],
            LookedForFixes = results.Contains(FixesReadRule),
        };
    }

    /// <summary>What the generator of Foundry says of a call, by the name of its properties.</summary>
    private static Dictionary<string, string> FixOf(JsonElement result) =>
        result.GetProperty("properties").GetProperty("customProperties").EnumerateObject().ToDictionary(property => property.Name, property => property.Value.GetString() ?? string.Empty);

    private static int Number(string number) => int.Parse(number, CultureInfo.InvariantCulture);

    private static Report ReportOf(JsonElement result, ILookup<string, string> written)
    {
        var place = result.GetProperty("locations")[0].GetProperty("physicalLocation");
        var region = place.GetProperty("region");
        return new Report(
            result.GetProperty("ruleId").GetString()!,
            result.TryGetProperty("level", out var level) && level.GetString() == "error" && !IsSuppressed(result),
            result.GetProperty("message").GetProperty("text").GetString() ?? string.Empty,
            FileOf(place.GetProperty("artifactLocation").GetProperty("uri").GetString()!, written),
            new Region(region.GetProperty("startLine").GetInt32(), region.GetProperty("startColumn").GetInt32(), region.GetProperty("endLine").GetInt32(), region.GetProperty("endColumn").GetInt32()));
    }

    /// <summary>Whether the code asks not to be told of it, which only a warning lets it, even one the build refuses.</summary>
    private static bool IsSuppressed(JsonElement result) => result.TryGetProperty("suppressions", out var asked) && asked.GetArrayLength() > 0;

    /// <summary>
    /// The file of a report: the file compiled that has this <c>file:</c> address, as the address alone does not tell a name that
    /// holds <c>%20</c> from one that holds a space; else what the address reads as, or a path a source generator made up, kept as it is.
    /// </summary>
    private static string FileOf(string uri, ILookup<string, string> written) =>
        !Uri.TryCreate(uri, UriKind.Absolute, out var address) || !address.IsFile ? uri : written[address.AbsoluteUri].FirstOrDefault() ?? address.LocalPath;

    private static string UriOf(string file) => Uri.TryCreate(file, UriKind.Absolute, out var address) ? address.AbsoluteUri : file;

    private sealed record Observation(string Project, string Framework, IReadOnlyList<string> Files, IReadOnlyList<Report> Reports)
    {
        /// <summary>The edits the generator of Foundry found.</summary>
        public IReadOnlyList<Dictionary<string, string>> Fixes { get; init; } = [];

        /// <summary>The calls it found no value for.</summary>
        public IReadOnlyList<Dictionary<string, string>> WithoutValue { get; init; } = [];

        /// <summary>Whether that generator ran.</summary>
        public bool LookedForFixes { get; init; }

        /// <summary>Whether it is of the project and the framework of this compilation.</summary>
        public bool IsOf(BuildFacts started) => Project == started.Project && Framework == started.Frameworks.First();
    }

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
