using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The document of a partner company as one JSON document (FR-601, FR-607, NFR-02), the same in the file and in the database
/// of the state: the company and, for each API open to it, its name, its version, the instant of the pass that verified it,
/// and its open part: what its contract says of it, its operations with the fields of their requests, and its verified
/// examples, each by its name, its technique, the status of its response and the instant the owner team last reviewed it.
/// Nothing else is written: these records are the white list of what a partner may read. A document that cannot be read
/// counts as no view and is reported: the next pass writes it again. A document written before the open part was holds no
/// operation: its APIs are listed, their pages wait for the next pass.
/// </summary>
internal static class PartnerCatalogueDocuments
{
    /// <summary>The document of this view.</summary>
    internal static byte[] DocumentOf(PartnerView view) => JsonSerializer.SerializeToUtf8Bytes(new StoredPartnerCatalogue(
        view.Catalogue.Company.Value,
        [.. view.Catalogue.Apis.Select(api => StoredApi(api, view.Content(api.Name)))]),
        StoredPartnerCatalogueJson.Default.StoredPartnerCatalogue);

    /// <summary>The view this document holds, when it is that of <paramref name="company"/>; none when it cannot be read, reported to <paramref name="skipped"/>.</summary>
    internal static PartnerView? ViewOf(ReadOnlySpan<byte> document, PartnerCompanyId company, Action<string> skipped)
    {
        try
        {
            var stored = JsonSerializer.Deserialize(document, StoredPartnerCatalogueJson.Default.StoredPartnerCatalogue);
            if (stored is not { Company: not null, Apis: not null } || stored.Company != company.Value
                || stored.Apis.Any(api => api is not { Name.Length: > 0, Version.Length: > 0, VerifiedAt: not null } || !Readable(api.Operations)))
            {
                return Skipped(skipped);
            }

            var catalogue = PartnerCatalogue.Of(company, stored.Apis.Select(api => new PartnerApi(ApiIdentity.Of(api.Name, api.Version), StoreFiles.Instant(api.VerifiedAt))));
            return new PartnerView(catalogue, [.. stored.Apis.Where(api => api.Operations is not null).Select(ContentOf)]);
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException)
        {
            return Skipped(skipped);
        }
    }

    /// <summary>Whether the open part of an API holds every member it needs; none is readable, as written before it was.</summary>
    private static bool Readable(IReadOnlyList<StoredPartnerOperation>? operations) =>
        operations is null || operations.All(operation => operation is { Key.Length: > 0, Fields: not null, Examples: not null }
            && operation.Fields.All(field => field is { Name: not null, Place: not null, Type: not null, Rules.Values: not null })
            && operation.Examples.All(example => example is { Name.Length: > 0, Technique: not null }));

    private static StoredPartnerApi StoredApi(PartnerApi api, PartnerApiContent? content) =>
        new(api.Api.Name.Value, api.Api.Version.Value, StoreFiles.InstantText(api.VerifiedAt))
        {
            Description = content?.Contract.Description,
            Operations = content is null ? null : [.. content.Contract.Operations.Select(operation => StoredOperation(operation, content.Examples))],
        };

    private static StoredPartnerOperation StoredOperation(CatalogueOperation operation, PartnerExamples examples) =>
        new(operation.Key, operation.Id, operation.Group, operation.Fields,
            [.. examples.For(new OperationKey(operation.Key)).Select(example => new StoredPartnerExample(
                example.Example.Name, example.Trace.Answer.Technique, example.Trace.Answer.Status,
                example.Trace.ReviewedAt is { } at ? StoreFiles.InstantText(at) : null))])
        {
            Description = operation.Description,
        };

    private static PartnerApiContent ContentOf(StoredPartnerApi api) => new(
        new ApiName(api.Name),
        new CatalogueOperationDescription([.. api.Operations!.Select(operation => new CatalogueOperation(operation.Key, operation.Id, operation.Group, operation.Fields)
        {
            Description = operation.Description,
        })])
        {
            Description = api.Description,
        },
        PartnerExamples.Of(api.Operations!.SelectMany(operation => operation.Examples.Select(example => new PartnerExample(
            new ExampleOfOperation(new OperationKey(operation.Key), example.Name),
            new PartnerExampleTrace(new ExampleAnswer(example.Technique, example.Status), example.ReviewedAt is { } at ? StoreFiles.Instant(at) : null))))));

    private static PartnerView? Skipped(Action<string> skipped)
    {
        // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
        skipped("Ignored the view of a partner company that cannot be read");
        return null;
    }
}

/// <summary>The document of a partner company as stored. Additions only.</summary>
internal sealed record StoredPartnerCatalogue(string Company, IReadOnlyList<StoredPartnerApi> Apis);

/// <summary>An API of the document of a partner company as stored, and its open part, none in a document written before it was.</summary>
internal sealed record StoredPartnerApi(string Name, string Version, string VerifiedAt)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<StoredPartnerOperation>? Operations { get; init; }
}

/// <summary>An operation of the open part of an API: its key, its <c>operationId</c>, its group, the fields of its request and its verified examples.</summary>
internal sealed record StoredPartnerOperation(string Key, string? Id, string? Group, IReadOnlyList<CatalogueField> Fields, IReadOnlyList<StoredPartnerExample> Examples)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }
}

/// <summary>A verified example as a partner reads it: its name, its technique, the status of its response, the instant the owner team last reviewed it.</summary>
internal sealed record StoredPartnerExample(string Name, string Technique, string? Status, string? ReviewedAt);

/// <summary>The JSON of a view, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(StoredPartnerCatalogue))]
internal sealed partial class StoredPartnerCatalogueJson : JsonSerializerContext;
