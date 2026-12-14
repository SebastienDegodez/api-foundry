using Foundry.Domain.Traffic;

namespace Foundry.Application.Traffic;

/// <summary>
/// Port: reads the calls a browser recorded in a HAR file (Anti-Corruption Layer over HAR 1.2, E2.17): each entry an
/// exchange of the same model as a span gives, nothing of the format's own types. Refuses what is not a HAR with
/// <see cref="RecordingNotReadableException"/>, one holding more entries than it reads with
/// <see cref="RecordingTooLargeException"/>.
/// </summary>
public interface IRecordingReaderGateway
{
    /// <summary>The recording these bytes hold: the caller bounds them.</summary>
    Recording Recording(ReadOnlyMemory<byte> file);

    /// <summary>The async twin of <see cref="Recording"/>: the same recording, read without blocking a thread.</summary>
    ValueTask<Recording> RecordingAsync(ReadOnlyMemory<byte> file, CancellationToken cancellationToken);
}
