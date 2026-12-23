using Foundry.Application.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The .NET projects of the copy of a repository, as MSBuild describes them (FR-505, <c>FoundryDescribe</c>), and those a client
/// matters to: the ones that compile it, then those that reference them, near or far. The others are not built: they may need
/// tools the person does not have, and hold no call of the client. One MSBuild could not evaluate, or that lacks a part, is told
/// (<see cref="Unread"/>): it may use the client too.
/// </summary>
internal sealed class ConsumerProjects
{
    private static readonly string[] Languages = ["*.csproj", "*.fsproj", "*.vbproj"];

    private readonly string copy;
    private readonly string repository;
    private readonly List<ConsumerProject> projects;

    /// <summary>The projects described in this folder, those of the <paramref name="copy"/> of this <paramref name="repository"/>.</summary>
    public ConsumerProjects(string descriptions, string copy, string repository)
    {
        (this.copy, this.repository) = (copy, repository);
        var described = Directory.EnumerateFiles(descriptions).Select(BuildFacts.Of).ToLookup(facts => facts.Project);
        projects = [.. Languages.SelectMany(language => Directory.EnumerateFiles(copy, language, SearchOption.AllDirectories)).Order(StringComparer.Ordinal)
            .Select(file => new ConsumerProject(file, [.. described[file]]))];
    }

    /// <summary>Every project of the copy, by path.</summary>
    public IReadOnlyList<ConsumerProject> All => projects;

    /// <summary>The projects that use this client, each after one it references.</summary>
    public IReadOnlyList<ConsumerProject> Using(string client) => Followed(projects.Where(project => project.Compiles(client)), (project, known) => project.Uses(known));

    /// <summary>The projects of which it is not known whether they use the client.</summary>
    public IEnumerable<ConsumerProject> Unread() => projects.Where(project => !project.IsEvaluated || project.LacksAPart(copy, repository));

    /// <summary>
    /// Refuses with <see cref="ConsumerBuildLeavesCopyException"/> to build these projects when one of them, or one they
    /// reference, would write out of the copy: in the repository perhaps.
    /// </summary>
    public void RequireInCopy(IEnumerable<ConsumerProject> built, string folder)
    {
        foreach (var project in Followed(built, (project, known) => known.Uses(project)))
        {
            if (project.OutOf(copy, repository) is { } place)
            {
                throw new ConsumerBuildLeavesCopyException(Path.GetRelativePath(folder, project.File).Replace('\\', '/'), place.Written);
            }
        }
    }

    /// <summary>These projects, then those this link leads to from one of them, near or far.</summary>
    private List<ConsumerProject> Followed(IEnumerable<ConsumerProject> from, Func<ConsumerProject, ConsumerProject, bool> leads)
    {
        var known = from.ToList();
        for (var added = known.ToList(); added.Count > 0; known.AddRange(added))
        {
            added = [.. projects.Where(project => !known.Contains(project) && added.Any(last => leads(project, last)))];
        }
        return known;
    }
}
