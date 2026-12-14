namespace Foundry.Api.Traffic;

/// <summary>Reads the body of an OTLP request within its deadline, a sender that closes or resets it told apart.</summary>
internal static class BoundedRead
{
    /// <summary>
    /// Fills the target from the body until it is full or the body ends, never reading once it is full (a read of no byte
    /// would wait for the next one), and answers how many bytes came: fails with
    /// <see cref="ReadTimeoutException"/> when the deadline passes first, with <see cref="ReadClosedException"/> when the
    /// sender closes or resets the request.
    /// </summary>
    public static async Task<int> FillAsync(Stream body, Memory<byte> target, CancellationToken deadline, CancellationToken aborted)
    {
        try
        {
            return await body.ReadAtLeastAsync(target, target.Length, throwOnEndOfStream: false, deadline);
        }
        catch (OperationCanceledException) when (!aborted.IsCancellationRequested)
        {
            throw new ReadTimeoutException();
        }
        catch (Exception closed) when (closed is IOException or OperationCanceledException)
        {
            throw new ReadClosedException(closed);
        }
    }
}
