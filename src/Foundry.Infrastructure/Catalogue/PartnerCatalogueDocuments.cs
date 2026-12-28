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
/// and its open part: what its contract says of it, its licence, its operations with the fields of their requests and of their responses, and its verified
/// examples, each by its name, its technique, the status of its response and the instant the owner team last reviewed it,
/// and the breaking changes of that open part whose migration guide is published (FR-609).
/// Nothing else is written: these records are the white list of what a partner may read. A document that cannot be read
/// counts as no view and is reported: the next pass writes it again. A document written before the open part was holds no
/// operation: its APIs are listed, their pages wait for the next pass.
/// </summary>
internal static class PartnerCatalogueDocuments
{
    /// <summary>The document of this view.</summary>
    internal static byte[] DocumentOf(PartnerView view) => JsonSerializer.SerializeToUtf8Bytes(new StoredPartnerCatalogue(
        view.Catalogue.Company.Text,
        [.. view.Catalogue.Apis.Select(api => StoredApi(api, view.Content(api.Name)))]),
        StoredPartnerCatalogueJson.Default.StoredPartnerCatalogue);

    /// <summary>The view this document holds, when it is that of <paramref name="company"/>; none when it cannot be read, reported to <paramref name="skipped"/>.</summary>
    internal static PartnerView? ViewOf(ReadOnlySpan<byte> document, PartnerCompanyId company, Action<string> skipped)
    {
        try
        {
            var stored = JsonSerializer.Deserialize(document, StoredPartnerCatalogueJson.Default.StoredPartnerCatalogue);
            if (stored is not { Company: not null, Apis: not null } || stored.Company != company.Text
                || stored.Apis.Any(api => api is not { Name.Length: > 0, Version.Length: > 0, VerifiedAt: not null } || !Readable(api.Operations) || !Readable(api.Changes)))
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
            && operation.Fields.All(Readable)
            && (operation.Answers ?? []).All(answer => answer is { Status: not null, Body.Fields: not null } && answer.Body.Fields.All(Readable))
            && operation.Examples.All(example => example is { Name.Length: > 0, Technique: not null }));

    private static bool Readable(CatalogueField field) => field is { Name: not null, Place: not null, Type: not null, Rules.Values: not null };

    /// <summary>Whether the breaking changes of an API hold every member they need; none is readable, as written before they were.</summary>
    private static bool Readable(IReadOnlyList<StoredPartnerVersion>? changes) =>
        changes is null || changes.All(version => version is { Current.Length: > 0, Proposed.Length: > 0, Changes: not null }
            && version.Changes.All(change => change is { Key.Length: > 0, Part: not null, Location: not null, Kind: not null, Value: not null, Sign: not null, Verdict: not null }));

    private static StoredPartnerApi StoredApi(PartnerApi api, PartnerApiContent? content) =>
        new(api.Api.Name.Value, api.Api.Version.Value, StoreFiles.InstantText(api.VerifiedAt))
        {
            Description = content?.Contract.Description,
            License = content?.Contract.License,
            Operations = content is null ? null : [.. content.Contract.Operations.Select(operation => StoredOperation(operation, content))],
            Changes = content is { Changes.Count: > 0 } ? [.. content.Changes.Select(StoredVersion)] : null,
        };

    private static StoredPartnerVersion StoredVersion(PartnerVersionChanges version) =>
        new(version.Release.Versions.Current.Value, version.Release.Versions.Proposed.Value, [.. version.Changes.Select(StoredChange)])
        {
            OnlyProposed = version.Release.Standing.Proposed,
            ServedUntil = version.Release.Standing.ServedUntil,
        };

    private static StoredPartnerChange StoredChange(PartnerChange change)
    {
        var ((operation, ((place, facet), (sign, verdict))), (reviewedOn, text)) = change;
        return new(operation.Key.Value, operation.Identifier?.Text, place.Part.Text, place.Location, facet.Kind.Text, facet.Value.Text, sign.Text, verdict.Text, reviewedOn)
        {
            Explanation = text.Explanation,
            Before = text.Code?.Before,
            After = text.Code?.After,
        };
    }

    private static StoredPartnerOperation StoredOperation(CatalogueOperation operation, PartnerApiContent content) =>
        new(operation.Key, operation.Id, operation.Group, operation.Fields,
            [.. content.Examples.For(new OperationKey(operation.Key)).Select(example => new StoredPartnerExample(
                example.Example.Name, example.Trace.Answer.Technique, example.Trace.Answer.Status,
                example.Trace.ReviewedAt is { } at ? StoreFiles.InstantText(at) : null))])
        {
            Description = operation.Description,
            Security = operation.Security,
            SecurityOptional = operation.SecurityOptional,
            Answers = StoredAnswersOf(operation, content.Contract.Answers),
        };

    /// <summary>The responses of the operation; none when the pass kept nothing of what they carry.</summary>
    private static List<StoredPartnerAnswer>? StoredAnswersOf(CatalogueOperation operation, IReadOnlyList<CatalogueAnswer> answers) =>
        answers.Where(answer => answer.Operation == operation.Key && answer.Body is not null).Select(answer => new StoredPartnerAnswer(answer.Status, answer.Body!)).ToList()
            is { Count: > 0 } kept ? kept : null;

    private static PartnerApiContent ContentOf(StoredPartnerApi api) => new(
        new ApiName(api.Name),
        new CatalogueOperationDescription([.. api.Operations!.Select(operation => new CatalogueOperation(operation.Key, operation.Id, operation.Group, operation.Fields)
        {
            Description = operation.Description,
            Security = operation.Security,
            SecurityOptional = operation.SecurityOptional,
        })])
        {
            Description = api.Description,
            License = api.License,
            Answers = [.. api.Operations!.SelectMany(operation => (operation.Answers ?? []).Select(answer =>
                new CatalogueAnswer(operation.Key, answer.Status, [.. answer.Body.Fields.Select(field => field.Name)]) { Body = answer.Body }))],
        },
        PartnerExamples.Of(api.Operations!.SelectMany(operation => operation.Examples.Select(example => new PartnerExample(
            new ExampleOfOperation(new OperationKey(operation.Key), example.Name),
            new PartnerExampleTrace(new ExampleAnswer(example.Technique, example.Status), example.ReviewedAt is { } at ? StoreFiles.Instant(at) : null))))))
    {
        Changes = [.. (api.Changes ?? []).Select(VersionOf)],
    };

    private static PartnerVersionChanges VersionOf(StoredPartnerVersion version) => new(
        new PartnerRelease(new ComparedVersions(new ApiVersion(version.Current), new ApiVersion(version.Proposed)), new ReleaseStanding(version.ServedUntil, version.OnlyProposed)),
        version.Changes.Select(ChangeOf).ToValueList());

    private static PartnerChange ChangeOf(StoredPartnerChange change) => new(
        new NamedChange(
            new OperationName(new OperationKey(change.Key), change.Id is { } id ? new OperationId(id) : null),
            new OperationChange(
                new ChangeSite(new ChangePlace(new MessagePart(change.Part), change.Location.ToValueList()), new ChangeFacet(new ChangeKind(change.Kind), new ChangeValue(change.Value))),
                new ChangeJudgement(new ChangeSign(change.Sign), new ChangeVerdict(change.Verdict)))),
        new PartnerGuide(change.ReviewedOn, new PartnerGuideText(change.Explanation, change.Before is { } before ? new CallPair(before, change.After) : null)));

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

    /// <summary>The licence its contract gives it (EP-006-S10); none when it gives none, or in a document written before it was.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CatalogueLicense? License { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<StoredPartnerOperation>? Operations { get; init; }

    /// <summary>The breaking changes of the open part whose guide is published (FR-609); none when there is none, or in a document written before they were.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<StoredPartnerVersion>? Changes { get; init; }
}

/// <summary>The breaking changes a version brings to the version in force, whether it is only proposed, and the date until which the version in force stays served.</summary>
internal sealed record StoredPartnerVersion(string Current, string Proposed, IReadOnlyList<StoredPartnerChange> Changes)
{
    /// <summary>Written only while the pull request that proposes it is not merged.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool OnlyProposed { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? ServedUntil { get; init; }
}

/// <summary>
/// A breaking change as a partner reads it: its operation, where it sits and what changed as <c>diff.classifier v1</c> gives
/// it, the day the owner team reviewed its guide, and what of the guide may leave the company.
/// </summary>
internal sealed record StoredPartnerChange(
    string Key, string? Id, string Part, IReadOnlyList<string> Location, string Kind, string Value, string Sign, string Verdict, DateOnly ReviewedOn)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Explanation { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Before { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? After { get; init; }
}

/// <summary>An operation of the open part of an API: its key, its <c>operationId</c>, its group, the fields of its request and its verified examples.</summary>
internal sealed record StoredPartnerOperation(string Key, string? Id, string? Group, IReadOnlyList<CatalogueField> Fields, IReadOnlyList<StoredPartnerExample> Examples)
{
    /// <summary>What each of its responses carries, but what is masked; none in a document written before it was.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<StoredPartnerAnswer>? Answers { get; init; }

    /// <summary>The accesses that open it, but those that would name what is masked; none in a document written before they were.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Security { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool SecurityOptional { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }
}

/// <summary>A response as a partner reads it: its status, and what of its content the owner team left open.</summary>
internal sealed record StoredPartnerAnswer(string Status, CatalogueAnswerBody Body);

/// <summary>A verified example as a partner reads it: its name, its technique, the status of its response, the instant the owner team last reviewed it.</summary>
internal sealed record StoredPartnerExample(string Name, string Technique, string? Status, string? ReviewedAt);

/// <summary>The JSON of a view, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(StoredPartnerCatalogue))]
internal sealed partial class StoredPartnerCatalogueJson : JsonSerializerContext;
