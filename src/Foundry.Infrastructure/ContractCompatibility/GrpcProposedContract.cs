using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The contract a pull request proposes for a gRPC service, from the <c>.proto</c> files it changes and those of the version in force: a pull
/// request holds only what it changes, and the contract of a service is its file and all that file imports.
/// </summary>
internal static class GrpcProposedContract
{
    /// <summary>The full names of the services these files declare, each once.</summary>
    internal static IReadOnlyList<string> ServicesOf(IEnumerable<GrpcContractFile> files) =>
        [.. files.Select(file => ProtoHeading.Of(file.Text)).SelectMany(ServicesOf).Distinct(StringComparer.Ordinal)];

    /// <summary>None when no file changed is one of this service.</summary>
    internal static string? Of(GrpcContractChange change)
    {
        var inForce = GrpcContractText.Of(change.InForce)!;
        IReadOnlyList<Read> held = [.. inForce.Files.Select(text => new Read(string.Empty, text, ProtoHeading.Of(text)))];
        IReadOnlyList<Read> changed = [.. change.Files.Select(file => new Read(file.Path, file.Text, ProtoHeading.Of(file.Text)))];
        var former = held.FirstOrDefault(file => ServicesOf(file.Heading).Contains(inForce.Service, StringComparer.Ordinal));
        var main = changed.FirstOrDefault(file => ServicesOf(file.Heading).Contains(change.Service, StringComparer.Ordinal))
            ?? (former is null ? null : changed.FirstOrDefault(file => file.Heading.Replaces(former.Heading)) ?? former);
        if (main is null)
        {
            return null;
        }

        var others = held.Where(file => file != main && !main.Heading.Replaces(file.Heading)).ToList();
        var imported = Imported(main, others, changed);
        return main == former && imported.Count == 0
            ? null
            : new GrpcContractText(change.Service, [main.Text, .. imported.Select(file => file.Text), .. others.Where(file => !imported.Any(taken => taken.Heading.Replaces(file.Heading))).Select(file => file.Text)]).Text();
    }

    /// <summary>The files changed that the main one imports, or that a file imported imports, however far.</summary>
    private static List<Read> Imported(Read main, IEnumerable<Read> held, IReadOnlyList<Read> changed)
    {
        List<Read> imported = [];
        var next = new Queue<Read>([main, .. held]);
        while (next.TryDequeue(out var file))
        {
            foreach (var found in changed.Where(other => other != main && !imported.Contains(other) && file.Heading.Imports.Any(other.IsAt)).ToList())
            {
                imported.Add(found);
                next.Enqueue(found);
            }
        }

        return imported;
    }

    private static IEnumerable<string> ServicesOf(ProtoHeading heading) => heading.Services.Select(service => heading.Package.Length == 0 ? service : heading.Package + "." + service);

    /// <summary>A file, where it is in the repository and what it names.</summary>
    private sealed record Read(string Path, string Text, ProtoHeading Heading)
    {
        /// <summary>Whether an import by this path is one of this file: a repository may keep its files under a folder, or import them from one above it.</summary>
        internal bool IsAt(string import) => Ends(Path, import) || Ends(import, Path);

        private static bool Ends(string path, string end) => path == end || path.EndsWith("/" + end, StringComparison.Ordinal);
    }
}
