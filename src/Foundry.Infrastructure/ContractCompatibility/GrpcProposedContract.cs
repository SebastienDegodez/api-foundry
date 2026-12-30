using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The contract a pull request proposes for a gRPC service, from the <c>.proto</c> files it changes and those of the version in force: a pull
/// request holds only what it changes, and the contract of a service is its file and all that file imports. When two files changed may be the
/// same one, nothing tells which the service uses: its contract then holds no file, and is not compared.
/// </summary>
internal static class GrpcProposedContract
{
    /// <summary>The full names of the services these files declare, each once.</summary>
    internal static IReadOnlyList<string> ServicesOf(IEnumerable<GrpcContractFile> files) =>
        [.. files.SelectMany(file => ProtoHeading.Of(file.Text).ServiceNames).Distinct(StringComparer.Ordinal)];

    /// <summary>None when no file changed is one of this service.</summary>
    internal static string? Of(GrpcContractChange change)
    {
        var inForce = GrpcContractText.Of(change.InForce)!;
        IReadOnlyList<ProposedProto> held = [.. inForce.Files.Select(text => ProposedProto.Of(string.Empty, text))];
        IReadOnlyList<ProposedProto> changed = [.. change.Files.Select(file => ProposedProto.Of(file.Path, file.Text))];
        var former = held.FirstOrDefault(file => file.Declares(inForce.Service));
        var mains = MainsOf(change.Service, former, changed);
        if (mains.Count == 0)
        {
            return null;
        }

        var others = held.Where(file => !mains.Any(main => main.Replaces(file))).ToList();
        var imported = new ProposedImports(changed.Except(mains), mains[0].Path).Of(mains, others);
        if (imported.Count == 0 && mains[0] == former)
        {
            return null;
        }

        IReadOnlyList<ProposedProto> proposed = [.. mains, .. imported];
        return new GrpcContractText(change.Service, AreAmbiguous(proposed) ? [] : [.. proposed.Concat(others.Where(file => !imported.Any(taken => taken.Replaces(file)))).Select(file => file.Text)]).Text();
    }

    /// <summary>The file of the service: the one changed that declares it, else the one that takes the place of its former file, else that one. Several when several may be.</summary>
    private static IReadOnlyList<ProposedProto> MainsOf(string service, ProposedProto? former, IReadOnlyList<ProposedProto> changed)
    {
        IReadOnlyList<ProposedProto> declaring = [.. changed.Where(file => file.Declares(service)).DistinctBy(file => file.Text)];
        if (declaring.Count > 0 || former is null)
        {
            return declaring;
        }

        IReadOnlyList<ProposedProto> replacing = [.. changed.Where(file => file.Replaces(former)).DistinctBy(file => file.Text)];
        return replacing.Count > 0 ? replacing : [former];
    }

    private static bool AreAmbiguous(IReadOnlyList<ProposedProto> files) =>
        files.SelectMany(file => file.Heading.Names).GroupBy(name => name, StringComparer.Ordinal).Any(named => named.Skip(1).Any());
}

/// <summary>A file, where it is in the repository, unknown for one of the version in force, and what it names.</summary>
internal sealed record ProposedProto(string Path, string Text, ProtoHeading Heading)
{
    internal static ProposedProto Of(string path, string text) => new(path.TrimStart('/'), text, ProtoHeading.Of(text));

    internal bool Declares(string service) => Heading.ServiceNames.Contains(service, StringComparer.Ordinal);

    internal bool Replaces(ProposedProto other) => Heading.Replaces(other.Heading);

    /// <summary>Whether an import by this path may be one of this file: a repository may keep its files under a folder, or import them from one above it.</summary>
    internal bool EndsAlike(string import) => Ends(Path, import) || Ends(import, Path);

    private static bool Ends(string path, string end) => path == end || path.EndsWith("/" + end, StringComparison.Ordinal);
}

/// <summary>
/// The files changed that others import. An import is the file at its path from the folder of the file that writes it, or from one above; only
/// when there is none, those that end alike, wherever the repository keeps them. A file of the version in force, whose folder nobody
/// knows, imports from that of the service.
/// </summary>
internal sealed class ProposedImports(IEnumerable<ProposedProto> changed, string service)
{
    private readonly IReadOnlyList<ProposedProto> changed = [.. changed];
    private readonly List<ProposedProto> imported = [];

    /// <summary>The files changed that these import, or that a file imported imports, however far; those of a file in force one of them replaces left out.</summary>
    internal IReadOnlyList<ProposedProto> Of(IEnumerable<ProposedProto> mains, IEnumerable<ProposedProto> held)
    {
        Follow(mains);
        foreach (var file in held.Where(file => !imported.Any(taken => taken.Replaces(file))))
        {
            Follow([file]);
        }

        return imported;
    }

    private void Follow(IEnumerable<ProposedProto> files)
    {
        var next = new Queue<ProposedProto>(files);
        while (next.TryDequeue(out var file))
        {
            foreach (var found in file.Heading.Imports.SelectMany(import => Found(file, import)).Except(imported).ToList())
            {
                imported.Add(found);
                next.Enqueue(found);
            }
        }
    }

    private IEnumerable<ProposedProto> Found(ProposedProto file, string import)
    {
        var at = FoldersOf(file.Path.Length == 0 ? service : file.Path).Select(folder => changed.FirstOrDefault(other => other.Path == folder + import)).OfType<ProposedProto>().FirstOrDefault();
        return at is null ? changed.Where(other => other.EndsAlike(import)).DistinctBy(other => other.Text) : [at];
    }

    /// <summary>The folder of this file, then each one above, with a last slash; the root of the repository is empty.</summary>
    private static IEnumerable<string> FoldersOf(string path)
    {
        for (var end = path.LastIndexOf('/'); end >= 0; end = path.LastIndexOf('/', end - 1))
        {
            yield return path[..(end + 1)];
        }

        yield return string.Empty;
    }
}
