namespace Foundry.Api.Traffic;

/// <summary>Reads the body of an OTLP request within its deadline, a sender that closes or resets it told apart.</summary>
internal static class BoundedRead
{
    /// <summary>
    /// Fills the target from the body until it is full or the body ends, and answers how many bytes came: fails with
    /// <see cref="ReadTimeoutException"/> when the deadline passes first, with <see cref="ReadClosedException"/> when the
    /// sender closes or resets the request.
    /// </summary>
    public static async Task<int> FillAsync(Stream body, Memory<byte> target, CancellationToken deadline, CancellationToken aborted)
    {
        var received = 0;
        try
        {
            var read = target.Length == 0 ? 0 : await body.ReadAsync(target, deadline);
            while (read > 0)
            {
                received += read;
                read = received == target.Length ? 0 : await body.ReadAsync(target[received..], deadline);
            }
        }
        catch (OperationCanceledException) when (!aborted.IsCancellationRequested)
        {
            throw new ReadTimeoutException();
        }
        catch (Exception closed) when (closed is IOException or OperationCanceledException)
        {
            throw new ReadClosedException(closed);
        }

        return received;
    }
}
