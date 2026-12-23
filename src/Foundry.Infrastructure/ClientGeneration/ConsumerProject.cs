using System.Text.RegularExpressions;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// A project of the copy of the repository as MSBuild evaluated it, for all its frameworks (FR-505): where its build writes, the
/// projects it references and the files it compiles.
/// </summary>
internal sealed partial class ConsumerProject
{
    private const string CSharp = ".csproj";
    private const string Output = "output";

    /// <summary>What MSBuild gives as the folder of the solution when it knows none; read as a pattern, it makes an item vanish.</summary>
    private const string NoSolution = "*Undefined*";

    private readonly IReadOnlyList<BuildFacts> evaluated;

    public ConsumerProject(string file, IReadOnlyList<BuildFacts> facts)
    {
        File = file;
        Frameworks = [.. facts.SelectMany(fact => fact.Frameworks).Distinct().Order(StringComparer.Ordinal)];
        evaluated = [.. facts.Where(fact => fact.Tells(Output))];
        References = Places("reference");
        Compiled = Places("compile");
    }

    public string File { get; }

    public IReadOnlyList<string> Frameworks { get; }

    public IReadOnlyList<Place> References { get; }

    public IReadOnlyList<Place> Compiled { get; }

    public bool IsInCSharp => Path.GetExtension(File) == CSharp;

    /// <summary>Whether MSBuild evaluated it for each of its frameworks.</summary>
    public bool IsEvaluated => Frameworks.Count > 0 && evaluated.SelectMany(fact => fact.Frameworks).Distinct().Count() == Frameworks.Count;

    /// <summary>Whether it names this project among those it references.</summary>
    public bool Uses(ConsumerProject other) => References.Any(reference => reference.Full == other.File);

    public bool Compiles(string client) => Compiled.Any(file => MigrationWorkspace.IsIn(file.Full, client));

    /// <summary>
    /// Whether it references a project the copy does not hold, or one by the folder of its solution when none is known, or
    /// compiles a file of the repository itself: what it uses is not what is analysed.
    /// </summary>
    public bool LacksAPart(string copy, string repository) => (evaluated.Any(facts => facts.Values("solution").Contains(NoSolution)) && FromTheSolution().IsMatch(System.IO.File.ReadAllText(File))) ||
        References.Any(reference => !IsHeld(reference, copy)) || Compiled.Any(file => MigrationWorkspace.IsIn(file.Full, repository));

    /// <summary>The first place its build would write in, or build a project in, out of the copy; or a file of the repository it compiles.</summary>
    public Place? OutOf(string copy, string repository) =>
        Places(Output).FirstOrDefault(place => !MigrationWorkspace.IsIn(place.Full, copy))
        ?? References.FirstOrDefault(reference => System.IO.File.Exists(reference.Full) && !MigrationWorkspace.IsIn(reference.Full, copy))
        ?? Compiled.FirstOrDefault(file => MigrationWorkspace.IsIn(file.Full, repository));

    private static bool IsHeld(Place reference, string copy) => MigrationWorkspace.IsIn(reference.Full, copy) && System.IO.File.Exists(reference.Full);

    private List<Place> Places(string fact) => [.. evaluated.SelectMany(facts => facts.Values(fact)).Distinct()
        .Select(written => new Place(written, Path.GetFullPath(written.Replace('\\', Path.DirectorySeparatorChar), Path.GetDirectoryName(File)!)))];

    [GeneratedRegex(@"<(ProjectReference|Compile)\b[^>]*\$\(SolutionDir\)", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex FromTheSolution();

    /// <summary>A place a project names: as it gives it once evaluated, and its full path.</summary>
    internal sealed record Place(string Written, string Full);
}
