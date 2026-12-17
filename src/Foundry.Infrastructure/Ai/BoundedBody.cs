namespace Foundry.Infrastructure.Ai;

/// <summary>
/// The body of an answer of an AI endpoint, read up to a bound (E4.5): beyond it, the rest is not read and the body is
/// none, as is the body of an answer that is not a 200, never read.
/// </summary>
internal static class BoundedBody
{
    /// <summary>The bounded body of a 200; none, unread, for any other status.</summary>
    internal static async Task<byte[]?> ReadAsync(HttpResponseMessage response, int longest, CancellationToken cancellation)
    {
        if (response.StatusCode != System.Net.HttpStatusCode.OK || response.Content.Headers.ContentLength > longest)
        {
            return null;
        }

        var stream = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false);
        await using (stream.ConfigureAwait(false))
        {
            return await ReadAsync(stream, longest, cancellation).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The bytes of the stream, none beyond <paramref name="longest"/>: one byte more than the bound is enough to tell
    /// it was passed, and the rest is never read. A stream cut by an error is none.
    /// </summary>
    internal static async Task<byte[]?> ReadAsync(Stream stream, int longest, CancellationToken cancellation)
    {
        var read = new MemoryStream();
        var buffer = new byte[Math.Min(8192, longest + 1)];
        try
        {
            while (true)
            {
                var count = await stream.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length, longest + 1 - (int)read.Length)), cancellation).ConfigureAwait(false);
                if (count == 0)
                {
                    return read.ToArray();
                }

                await read.WriteAsync(buffer.AsMemory(0, count), cancellation).ConfigureAwait(false);
                if (read.Length > longest)
                {
                    return null;
                }
            }
        }
        catch (Exception cut) when (cut is IOException or HttpRequestException or ObjectDisposedException)
        {
            return null;
        }
    }
}
