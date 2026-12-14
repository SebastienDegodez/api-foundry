using System.Net;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>
/// The body of a call that sends its first bytes, then holds, as a slow or stalled Collector does: until the test sends the
/// rest and ends it, or until the call is cancelled.
/// </summary>
internal sealed class HeldContent(byte[] first) : HttpContent
{
    private readonly TaskCompletionSource written = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<byte[]> rest = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Completes once the first bytes are sent.</summary>
    public Task Written => written.Task;

    /// <summary>Sends the rest of the body and ends it.</summary>
    public void Release(byte[] last) => rest.TrySetResult(last);

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) =>
        SerializeToStreamAsync(stream, context, CancellationToken.None);

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
    {
        await stream.WriteAsync(first, cancellationToken);
        await stream.FlushAsync(cancellationToken);
        written.TrySetResult();
        await stream.WriteAsync(await rest.Task.WaitAsync(cancellationToken), cancellationToken);
    }

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }
}
