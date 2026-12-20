using System.Text;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// A journal of JSON lines in the folder the replicas share: read under a shared lock, appended under the exclusive lock of
/// the file after reading it under the same lock, so that two replicas never append what the journal already keeps; never
/// rewritten, never through a link.
/// </summary>
internal sealed class JsonLinesFile(string file)
{
    /// <summary>The lines that are not blank, in their order; none before the first one.</summary>
    internal async Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(file))
        {
            return [];
        }

        StoreFiles.RefuseLinks(file);
        await using var stream = await StoreFiles.OpenAsync(file, FileMode.Open, FileAccess.Read, FileShare.Read, cancellationToken);
        return await LinesAsync(stream, cancellationToken);
    }

    /// <summary>Appends <paramref name="line"/> unless <paramref name="kept"/> says the lines read under the lock already keep it.</summary>
    internal async Task AppendUnlessAsync(Func<IReadOnlyList<string>, bool> kept, string line, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await using var stream = await StoreFiles.OpenAsync(file, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, cancellationToken);
            if (kept(await LinesAsync(stream, cancellationToken)))
            {
                return;
            }

            stream.Seek(0, SeekOrigin.End);
            await stream.WriteAsync(Encoding.UTF8.GetBytes(line + "\n"), cancellationToken);
            await stream.FlushAsync(cancellationToken);
            stream.Flush(flushToDisk: true);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The lines that are not blank, read from the start; a line torn by a crash is skipped as unreadable.</summary>
    private static async Task<List<string>> LinesAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, new UTF8Encoding(false, false), detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        var text = await reader.ReadToEndAsync(cancellationToken);
        return [.. text.Split('\n').Where(line => !string.IsNullOrWhiteSpace(line))];
    }
}
