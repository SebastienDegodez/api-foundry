using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;

namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// Writes the fixes of a migration in the repository, from the folder the command runs in, <paramref name="folder"/> (FR-505).
/// All or none: every file is checked first, still the text the fixes were made on, and its new content is written whole beside it;
/// only then does each take the place of its file, at once, so that a file is never half written, even by a run killed. When one
/// cannot, those already in place are put back; a run killed between two files cannot, and the next one fixes those left. Each keeps
/// its encoding and its Unix rights, but it is another file: a hard link, an owner or a Windows access list is not kept. Git is not asked: work not committed is
/// left as it is around the lines fixed.
/// </summary>
internal sealed class FixedRepositoryFiles(string folder)
{
    public Task WriteAsync(IReadOnlyList<FixedFile> files, CancellationToken cancellationToken) => WriteAsync(files, (from, to) => File.Move(from, to, overwrite: true), cancellationToken);

    /// <summary>Writes with this way of putting a file in the place of another.</summary>
    internal async Task WriteAsync(IReadOnlyList<FixedFile> files, Action<string, string> put, CancellationToken cancellationToken)
    {
        var written = new List<Replacement>();
        try
        {
            var refused = new List<RepositoryPath>();
            foreach (var file in files)
            {
                if (await PreparedAsync(file, cancellationToken) is { } prepared)
                {
                    written.Add(prepared);
                    continue;
                }
                refused.Add(file.Read.Path);
            }
            if (refused.Count > 0)
            {
                throw new FixesNotWrittenException(refused, []);
            }
            cancellationToken.ThrowIfCancellationRequested();
            // From here on, a stop asked no longer cuts it: the files left are put in place, or all are put back.
            PutInPlace(written, put);
        }
        finally
        {
            written.ForEach(file => File.Delete(file.New));
        }
    }

    /// <summary>The new content of this file, written beside it; none when the file is no longer the one read, or cannot be written.</summary>
    private async Task<Replacement?> PreparedAsync(FixedFile file, CancellationToken cancellationToken)
    {
        var place = Path.Combine(folder, file.Read.Path.Value);
        if (!new ConsumerFiles(folder, folder).IsOfTheRepository(file.Read.Path) || new FileInfo(place).IsReadOnly)
        {
            return null;
        }
        var made = Path.Combine(Path.GetDirectoryName(place)!, "." + Path.GetFileName(place) + "." + Guid.NewGuid().ToString("N") + ".foundry");
        try
        {
            var bytes = await File.ReadAllBytesAsync(place, cancellationToken);
            if (EncodedText.Of(bytes) is not { } read || read.Text != file.Read.Text)
            {
                return null;
            }
            await WriteAsync(made, read.With(file.Text), place, cancellationToken);
            return new Replacement(file.Read.Path, place, made, bytes);
        }
        catch (OperationCanceledException)
        {
            File.Delete(made);
            throw;
        }
        catch (Exception closed) when (closed is IOException or UnauthorizedAccessException)
        {
            File.Delete(made);
            return null;
        }
    }

    private static void PutInPlace(List<Replacement> files, Action<string, string> put)
    {
        for (var rank = 0; rank < files.Count; rank++)
        {
            try
            {
                put(files[rank].New, files[rank].Place);
            }
            catch (Exception closed) when (closed is IOException or UnauthorizedAccessException)
            {
                throw new FixesNotWrittenException([files[rank].File], [.. files.Take(rank).Where(file => !IsPutBack(file)).Select(file => file.File)]);
            }
        }
    }

    /// <summary>Whether the file has its former content again.</summary>
    private static bool IsPutBack(Replacement file)
    {
        try
        {
            File.WriteAllBytes(file.Place, file.Former);
            return true;
        }
        catch (Exception closed) when (closed is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Writes these bytes in a new file that has the rights of this one.</summary>
    private static async Task WriteAsync(string file, byte[] bytes, string like, CancellationToken cancellationToken)
    {
        await File.WriteAllBytesAsync(file, bytes, cancellationToken);
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(file, File.GetUnixFileMode(like));
        }
    }

    /// <summary>A file to replace: its place, the new content beside it, and the former one.</summary>
    private sealed record Replacement(RepositoryPath File, string Place, string New, byte[] Former);
}
