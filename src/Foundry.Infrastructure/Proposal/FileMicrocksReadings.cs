using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The last reading of Microcks of each team space (FR-104, NFR-03), kept on disk beside its delivered examples journal so
/// that it survives a restart and every replica serves the same one: one JSON document,
/// <c>&lt;directory&gt;/&lt;team space&gt;/microcks-reading.json</c>, written beside and moved in place at each reading, so that
/// a reader sees the former or the next document whole. Only the projector writes it, one replica at a time. A document it
/// cannot read (torn, or written by a later version) counts as no reading and is reported to <c>skipped</c>: the next pass
/// writes it again. Names and dates only, never a value of an example (NFR-02). A team space reads only its own (§11
/// Isolation).
/// </summary>
public sealed class FileMicrocksReadings : IMicrocksReadingStoreGateway
{
    private const string FileName = "microcks-reading.json";

    private readonly string directory;
    private readonly Action<string> skipped;

    /// <param name="directory">The folder holding every team space (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public FileMicrocksReadings(string directory, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = Path.GetFullPath(directory);
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public void Write(TeamSpaceId teamSpaceId, MicrocksReading reading)
    {
        var file = Prepared(teamSpaceId, reading);
        var gate = StoreFiles.InProcess(file);
        gate.Wait();
        try
        {
            StoreFiles.RefuseLinks(file);
            StoreFiles.Replace(file, Document(reading));
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask WriteAsync(TeamSpaceId teamSpaceId, MicrocksReading reading, CancellationToken cancellationToken)
    {
        var file = Prepared(teamSpaceId, reading);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            StoreFiles.RefuseLinks(file);
            await StoreFiles.ReplaceAsync(file, Document(reading), cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The file of the team space's reading, for the synchronous and the asynchronous writes; its folder exists.</summary>
    private string Prepared(TeamSpaceId teamSpaceId, MicrocksReading reading)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(reading);
        var file = FileOf(teamSpaceId);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        return file;
    }

    private static byte[] Document(MicrocksReading reading) =>
        JsonSerializer.SerializeToUtf8Bytes(StoredReading.Of(reading), StoredReadingJson.Default.StoredReading);

    public MicrocksReading? Read(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = FileOf(teamSpaceId);
        var gate = StoreFiles.InProcess(file);
        gate.Wait();
        try
        {
            StoreFiles.RefuseLinks(file);
            if (!File.Exists(file))
            {
                return null;
            }

            try
            {
                return Recalled(File.ReadAllBytes(file));
            }
            catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
            {
                return Ignored(file, unreadable);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask<MicrocksReading?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = FileOf(teamSpaceId);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            StoreFiles.RefuseLinks(file);
            if (!File.Exists(file))
            {
                return null;
            }

            try
            {
                return Recalled(await File.ReadAllBytesAsync(file, cancellationToken).ConfigureAwait(false));
            }
            catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable) && unreadable is not OperationCanceledException)
            {
                return Ignored(file, unreadable);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    private static MicrocksReading? Recalled(byte[] document) =>
        JsonSerializer.Deserialize(document, StoredReadingJson.Default.StoredReading)?.Reading();

    private MicrocksReading? Ignored(string file, Exception unreadable)
    {
        // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
        skipped(Printable.Of($"Ignored the unreadable reading of Microcks {file}: {unreadable.Message}"));
        return null;
    }

    private string FileOf(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value, FileName);
}

/// <summary>The last reading of Microcks of a team space as a file: when, and each example of the journal. Additions only.</summary>
internal sealed record StoredReading(string ReadAt, List<StoredExample> Examples)
{
    internal static StoredReading Of(MicrocksReading reading) => new(StoreFiles.InstantText(reading.ReadAt), [.. reading.Examples.Select(StoredExample.Of)]);

    internal MicrocksReading Reading() => new(StoreFiles.Instant(ReadAt), Examples.Select(example => example.Read()));
}

/// <summary>
/// One example of the journal, by API, version, operation and name, and what Microcks held of it: its import
/// (<c>not-imported</c>, <c>imported</c>, <c>not-yet-in-later-version</c>), the later version, its last test.
/// </summary>
internal sealed record StoredExample(string Api, string Version, string Operation, string Example, string Import, string? LaterVersion, StoredTest? LastTest)
{
    internal static StoredExample Of(ExampleReading read)
    {
        var (subject, state) = (read.Subject, read.State);
        return new(subject.Api.Name.Value, subject.Api.Version.Value, subject.Key.Operation.Value, subject.Key.ItemName.Value,
            state.Import.Kind.Text(), state.Import.LaterVersion?.Value, state.LastTest is { } test ? new StoredTest(test.Outcome.Text(), StoreFiles.InstantText(test.At)) : null);
    }

    internal ExampleReading Read() => new(
        new ExampleSubject(ApiIdentity.Of(Api, Version), new ReviewItemKey(new OperationKey(Operation), new ItemName(Example))),
        new ExampleInMicrocks(new ImportState(MicrocksImports.WithText(Import), LaterVersion is null ? null : new ApiVersion(LaterVersion)),
            LastTest is null ? null : new LastTest(TestOutcomes.WithText(LastTest.Outcome), StoreFiles.Instant(LastTest.At))));
}

/// <summary>The last test of an example: <c>passed</c> or <c>failed</c>, and when it was launched.</summary>
internal sealed record StoredTest(string Outcome, string At);

/// <summary>The JSON of the reading, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(StoredReading))]
internal sealed partial class StoredReadingJson : JsonSerializerContext;
