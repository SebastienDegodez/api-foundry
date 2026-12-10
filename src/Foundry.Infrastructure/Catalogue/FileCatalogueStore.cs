using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The catalogue kept as files in the directory shared by the replicas (<c>foundry.decisions.directory</c>), under
/// <c>.catalogue/</c>, which no team space can be named (a team space never starts with <c>.</c>): the internal view in
/// <c>internal.json</c>, written beside then moved in place, so that a reader sees the former or the next document whole
/// and a crash while writing keeps the former. A document it cannot read (written by a later version) counts as no
/// catalogue and is reported to <c>skipped</c>: the next pass writes it again.
/// </summary>
public sealed class FileCatalogueStore : ICatalogueStoreGateway
{
    /// <summary>The folder of the catalogue in the shared directory.</summary>
    internal const string Folder = ".catalogue";

    private const string FileName = "internal.json";

    private readonly string file;
    private readonly Action<string> skipped;

    /// <param name="directory">The folder shared by the replicas (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public FileCatalogueStore(string directory, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        file = Path.Combine(Path.GetFullPath(directory), Folder, FileName);
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public void Write(InternalCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        lock (StoreFiles.InProcess(file))
        {
            StoreFiles.RefuseLinks(file);
            StoreFiles.Replace(file, JsonSerializer.SerializeToUtf8Bytes(StoredCatalogue.Of(catalogue), StoredCatalogueJson.Default.StoredCatalogue));
        }
    }

    public InternalCatalogue? Read()
    {
        lock (StoreFiles.InProcess(file))
        {
            StoreFiles.RefuseLinks(file);
            return File.Exists(file) ? Parsed(file) : null;
        }
    }

    private InternalCatalogue? Parsed(string document)
    {
        try
        {
            return JsonSerializer.Deserialize(File.ReadAllBytes(document), StoredCatalogueJson.Default.StoredCatalogue)?.Catalogue();
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped($"Ignored the unreadable catalogue {document}: {unreadable.Message}");
            return null;
        }
    }
}

/// <summary>The internal view of the catalogue as a file. Additions only.</summary>
internal sealed record StoredCatalogue(string ProjectedAt, List<StoredCatalogueApi> Apis)
{
    internal static StoredCatalogue Of(InternalCatalogue catalogue) =>
        new(StoreFiles.InstantText(catalogue.ProjectedAt), [.. catalogue.Entries.Select(StoredCatalogueApi.Of)]);

    internal InternalCatalogue Catalogue() => InternalCatalogue.Of(Apis.Select(api => api.Entry()), StoreFiles.Instant(ProjectedAt));
}

/// <summary>
/// One API of the catalogue: its owner's knowledge as a constant name (<c>KNOWN</c>, <c>UNKNOWN</c>), a known owner of no
/// team being common; its import date in ISO-8601, UTC, absent when Microcks gave none.
/// </summary>
internal sealed record StoredCatalogueApi(string Name, string Version, string Protocol, StoredOwner Owner, string? ImportedAt = null)
{
    internal static StoredCatalogueApi Of(CatalogueEntry entry) => new(
        entry.Api.Identity.Name.Value, entry.Api.Identity.Version.Value, entry.Api.Protocol.Name, StoredOwner.Of(entry.Import.Owner),
        entry.Import.Date.At is { } importedAt ? StoreFiles.InstantText(importedAt) : null);

    internal CatalogueEntry Entry() => new(
        new ServedApi(ApiIdentity.Of(Name, Version), new ApiProtocol(Protocol)),
        new ApiImport(Owner.Owner(), new ImportDate(ImportedAt is { } importedAt ? StoreFiles.Instant(importedAt) : null)));
}

/// <summary>The owner of an API of the catalogue: whether Foundry knows it, and its teams.</summary>
internal sealed record StoredOwner(string Knowledge, List<string> Teams)
{
    internal static StoredOwner Of(ApiOwner owner) =>
        new(StoreFiles.ConstantName(owner.Knowledge.ToString()), [.. owner.Teams.Select(team => team.Value)]);

    internal ApiOwner Owner() => new(Teams.Select(team => new TeamSpaceId(team)), KnowledgeOf(Knowledge));

    // Stryker disable once String : exception message, the document is skipped and the text only goes to the log
    private static OwnerKnowledge KnowledgeOf(string name) =>
        Enum.GetValues<OwnerKnowledge>().Where(knowledge => StoreFiles.ConstantName(knowledge.ToString()) == name).Select(knowledge => (OwnerKnowledge?)knowledge).FirstOrDefault()
        ?? throw new FormatException("Unknown owner knowledge: " + name);
}

/// <summary>The JSON of the catalogue document, generated at build time (Native AOT, no reflection): camel-case names, every field but the import date required.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(StoredCatalogue))]
internal sealed partial class StoredCatalogueJson : JsonSerializerContext;
