using System.Text;
using Foundry.Application.Traffic;
using Foundry.Domain.Traffic;

namespace Foundry.UnitTest.HarImport;

/// <summary>
/// In-memory double of the HAR reader: answers the recording a scenario prepared for a file. The HAR reader itself, its
/// bounds and its refusals are proven by <see cref="HarRecordingsTests"/> on the reference HAR files.
/// </summary>
internal sealed class InMemoryRecordings : IRecordingReaderGateway
{
    public ValueTask<Recording> RecordingAsync(ReadOnlyMemory<byte> file, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Recording(file));

    private readonly Dictionary<string, Recording> files = [];

    /// <summary>A file the reader reads as this recording.</summary>
    public ReadOnlyMemory<byte> File(string name, Recording recording)
    {
        files[name] = recording;
        return Encoding.UTF8.GetBytes(name);
    }

    public Recording Recording(ReadOnlyMemory<byte> file) => files[Encoding.UTF8.GetString(file.Span)];
}
