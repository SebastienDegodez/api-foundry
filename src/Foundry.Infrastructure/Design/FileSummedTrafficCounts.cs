using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The sum of the counts of every replica kept as a file per team space in the directory shared by the replicas
/// (<c>foundry.decisions.directory</c>): <c>&lt;team space&gt;/traffic-counts.json</c>, written beside then moved in place
/// (FR-102, FR-103), so that a reader sees the former or the next sum whole. Names and numbers only. A document it cannot
/// read (written by a later version) counts as none and is reported to <c>skipped</c>: the next pass writes it again.
/// Never through a link.
/// </summary>
public sealed class FileSummedTrafficCounts : ISummedTrafficCountsGateway
{
    private const string FileName = "traffic-counts.json";

    private readonly string directory;
    private readonly Action<string> skipped;

    /// <param name="directory">The folder shared by the replicas (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public FileSummedTrafficCounts(string directory, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        this.directory = Path.GetFullPath(directory);
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public SummedTrafficCounts? Read(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = FileOf(teamSpaceId);
        StoreFiles.RefuseLinks(file);
        if (!File.Exists(file))
        {
            return null;
        }

        try
        {
            return Parsed(File.ReadAllBytes(file));
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped($"Ignored the unreadable traffic counts {file}: {unreadable.Message}");
            return null;
        }
    }

    public async ValueTask<SummedTrafficCounts?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = FileOf(teamSpaceId);
        StoreFiles.RefuseLinks(file);
        if (!File.Exists(file))
        {
            return null;
        }

        try
        {
            return Parsed(await File.ReadAllBytesAsync(file, cancellationToken));
        }
        catch (Exception unreadable) when (unreadable is not OperationCanceledException && !StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped($"Ignored the unreadable traffic counts {file}: {unreadable.Message}");
            return null;
        }
    }

    public void Write(TeamSpaceId teamSpaceId, SummedTrafficCounts counts)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(counts);
        var file = FileOf(teamSpaceId);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        gate.Wait();
        try
        {
            StoreFiles.RefuseLinks(file);
            StoreFiles.Replace(file, Document(counts));
        }
        finally
        {
            gate.Release();
        }
    }

    public async ValueTask WriteAsync(TeamSpaceId teamSpaceId, SummedTrafficCounts counts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(counts);
        var file = FileOf(teamSpaceId);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await StoreFiles.ReplaceAsync(file, Document(counts), cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The sum the document holds, none when it holds none; the same for the synchronous and the asynchronous reads.</summary>
    private static SummedTrafficCounts? Parsed(byte[] document) =>
        JsonSerializer.Deserialize(document, StoredTrafficSumJson.Default.StoredTrafficSum)?.Sum();

    /// <summary>The document written for the sum: the same bytes for the synchronous and the asynchronous writes.</summary>
    private static byte[] Document(SummedTrafficCounts counts) =>
        JsonSerializer.SerializeToUtf8Bytes(StoredTrafficSum.Of(counts), StoredTrafficSumJson.Default.StoredTrafficSum);

    private string FileOf(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value, FileName);
}

/// <summary>The sum as a file: when it was summed, the window in seconds, its APIs. Additions only.</summary>
internal sealed record StoredTrafficSum(string CountedAt, long WindowSeconds, List<StoredSummedApi> Apis)
{
    internal static StoredTrafficSum Of(SummedTrafficCounts counts) => new(
        StoreFiles.InstantText(counts.CountedAt),
        (long)counts.Window.TotalSeconds,
        [.. counts.Apis.Select(api => new StoredSummedApi(api.ApiName, api.ApiVersion, [.. api.Operations.Select(StoredSummedOperation.Of)]))]);

    internal SummedTrafficCounts Sum() => new(
        StoreFiles.Instant(CountedAt),
        TimeSpan.FromSeconds(WindowSeconds),
        [.. Apis.Select(api => new SummedTrafficCounts.ApiCounts(api.Name, api.Version, [.. api.Operations.Select(operation => operation.Counted())]))]);
}

/// <summary>One API of the sum: its name, its version and its operations.</summary>
internal sealed record StoredSummedApi(string Name, string Version, List<StoredSummedOperation> Operations);

/// <summary>One operation of the sum: its calls, its declared body fields and its divergences with their calls.</summary>
internal sealed record StoredSummedOperation(string Operation, int Calls, List<StoredSummedField> Fields, List<StoredSummedDivergence> Divergences)
{
    internal static StoredSummedOperation Of(SummedTrafficCounts.OperationCounted operation) => new(
        operation.Operation,
        operation.Calls,
        [.. operation.Fields.Select(field => new StoredSummedField(field.Part, [.. field.Path], field.Calls))],
        [.. operation.Divergences.Select(divergence => new StoredSummedDivergence(
            divergence.Part, divergence.Location, [.. divergence.Path], divergence.Rule, divergence.Calls))]);

    internal SummedTrafficCounts.OperationCounted Counted() => new(
        Operation,
        Calls,
        [.. Fields.Select(field => new SummedTrafficCounts.FieldCounted(field.Part, [.. field.Path], field.Calls))],
        [.. Divergences.Select(divergence => new SummedTrafficCounts.DivergenceCounted(
            divergence.Part, divergence.Location, [.. divergence.Path], divergence.Rule, divergence.Calls))]);
}

/// <summary>A declared body field: its part, its path and the calls it appears in.</summary>
internal sealed record StoredSummedField(string Part, List<string> Path, int Calls);

/// <summary>A divergence: its part, its location, its path, its rule and its calls.</summary>
internal sealed record StoredSummedDivergence(string Part, string Location, List<string> Path, string Rule, int Calls);

/// <summary>The JSON of the sum, generated at build time (Native AOT, no reflection): camel-case names, every field required.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(StoredTrafficSum))]
internal sealed partial class StoredTrafficSumJson : JsonSerializerContext;
