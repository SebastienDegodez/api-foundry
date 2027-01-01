using System.Text;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The last reading of Microcks in the directory the replicas share (<c>foundry.decisions.directory</c>): one file per document,
/// <c>.microcks/&lt;identifier&gt;.json</c>, written beside then moved in place, never through a link.
/// </summary>
internal sealed class FileMicrocksDocuments(string directory) : IMicrocksDocuments
{
    private const string Extension = ".json";

    private readonly string folder = Path.Combine(Path.GetFullPath(directory), ".microcks");

    public async Task<string?> ReadAsync(string id, CancellationToken cancellationToken)
    {
        var file = FileOf(id);
        return File.Exists(file) ? await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false) : null;
    }

    public async Task WriteAsync(string id, string document, CancellationToken cancellationToken)
    {
        var file = FileOf(id);
        Directory.CreateDirectory(folder);
        await StoreFiles.ReplaceAsync(file, Encoding.UTF8.GetBytes(document), cancellationToken).ConfigureAwait(false);
    }

    public Task KeepOnlyAsync(IReadOnlySet<string> ids, CancellationToken cancellationToken)
    {
        foreach (var gone in Directory.EnumerateFiles(folder, "*" + Extension).Where(file => !ids.Contains(Path.GetFileNameWithoutExtension(file))).ToList())
        {
            File.Delete(gone);
        }

        return Task.CompletedTask;
    }

    private string FileOf(string id)
    {
        var file = Path.Combine(folder, id + Extension);
        StoreFiles.RefuseLinks(file);
        return file;
    }
}
