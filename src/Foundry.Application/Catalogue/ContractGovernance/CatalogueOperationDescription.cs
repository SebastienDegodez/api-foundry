using System.Text.Json.Serialization;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The operations a contract text describes, as the catalogue keeps them (FR-103): its own record, so that the projection
/// and its stores never read the published records of Contract governance. The shape is the one stored: its property names
/// and their order are the stored JSON, which must not change.
/// </summary>
public sealed record CatalogueOperationDescription(IReadOnlyList<CatalogueOperation> Operations)
{
    /// <summary>What the contract says of the API (<c>info.description</c>), as written; none when it gives none, or when the document was kept before it was (EP-001-S18).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    /// <summary>The licence the contract gives the API, which the partners read (EP-006-S10); none when it gives none, or when the document was kept before it was.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CatalogueLicense? License { get; init; }

    /// <summary>
    /// The last comparison of this version with its observed traffic that a pass read whole, whatever the window of the traffic holds
    /// since; without one, a comparison read in part; none when the document was kept before it was said, or while nobody can tell. Never part of a page: only the points of an API count it.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CatalogueTrafficComparison? Compared { get; init; }

    /// <summary>
    /// Whether Foundry compared this version with the one before it, known since: it stays once its comparison is replaced; none while
    /// there is nothing before it, or when nobody can tell. Never part of a page: only the points of an API count it.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? ChangesTold { get; init; }

    /// <summary>
    /// The responses of these operations, kept apart from them: the page of one operation reads them, and the masks of the owner
    /// team (FR-602), never a list of operations (<see cref="IKeptApiOperationsGateway.AnswersOfAsync"/>).
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<CatalogueAnswer> Answers { get; init; } = [];

    /// <summary>
    /// The text of the contract they come from, kept apart too: the mocks of the partners are written from it (FR-604,
    /// <see cref="IKeptContractTextsGateway"/>) and the points of the contract counted, those of an Events API included.
    /// </summary>
    [JsonIgnore]
    public string? Text { get; init; }

    /// <summary>
    /// The channels of an Events API, kept apart too: only the internal portal reads them (<see cref="IKeptEventChannelsGateway"/>); none
    /// for an API of another protocol.
    /// </summary>
    [JsonIgnore]
    public CatalogueChannels? Channels { get; init; }

    /// <summary>
    /// The schema of a GraphQL API, kept apart too: only the internal portal reads it (<see cref="IKeptGraphQlGateway"/>); none for an API
    /// of another protocol.
    /// </summary>
    [JsonIgnore]
    public CatalogueGraphQl? GraphQl { get; init; }

    /// <summary>
    /// The contract of a gRPC service, kept apart too: only the internal portal reads it (<see cref="IKeptGrpcGateway"/>); none for an API
    /// of another protocol.
    /// </summary>
    [JsonIgnore]
    public CatalogueGrpc? Grpc { get; init; }

    /// <summary>Whether Microcks held the <c>.proto</c> file of these methods at the last pass, so that it can be downloaded; not said for another protocol.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool GrpcProtoHeld { get; init; }

    /// <summary>Whether Microcks held the GraphQL schema of these operations at the last pass, so that it can be downloaded; not said for another protocol.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool GraphQlSchemaHeld { get; init; }

    /// <summary>
    /// Whether Microcks held the AsyncAPI contract of these operations at the last pass, so that it can be downloaded; not said for an
    /// OpenAPI contract, without which nothing is kept, nor by a document kept before it was.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool EventContractHeld { get; init; }
}

/// <summary>
/// The last time the contract of this version was compared with observed traffic, and whether every divergence found was accepted or
/// corrected, none when nobody can tell; no date when no pass ever saw traffic of it.
/// </summary>
public sealed record CatalogueTrafficComparison(DateTimeOffset? At, bool? Settled)
{
    /// <summary>No traffic of it was ever compared.</summary>
    internal static CatalogueTrafficComparison Never { get; } = new(null, false);
}

/// <summary>The licence of an API as <c>ApiLicense</c> reads it: its name, and the https address of its terms, none when the contract gives none that can be followed.</summary>
public sealed record CatalogueLicense(string Name, string? Url)
{
    /// <summary>All it writes, to be searched for what may not be read.</summary>
    internal string Text => Name + " " + Url;
}

/// <summary>
/// The response of this status of an operation, named by its verb and path, with the names of its fields: all a mask needs of them
/// (FR-602).
/// </summary>
public sealed record CatalogueAnswer(string Operation, string Status, IReadOnlyList<string> Fields)
{
    /// <summary>What it carries, for the page of the operation; none when the document was kept before it was.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CatalogueAnswerBody? Body { get; init; }
}

/// <summary>
/// What a response carries: whether Foundry could read it in the contract, the type of its content, none for a response declared
/// without content, and its fields with their type and rules, those of an item when it is a list (<c>[].id</c>).
/// </summary>
public sealed record CatalogueAnswerBody(bool Readable, CatalogueFieldType? Type, IReadOnlyList<CatalogueField> Fields)
{
    /// <summary>What the contract says of the response, as written; none when it gives none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }
}

/// <summary>
/// An operation of a contract: its verb and path (<c>POST /refunds</c>), its <c>operationId</c> and its group, its first
/// tag, none when the contract gives none; and the fields of its request.
/// </summary>
public sealed record CatalogueOperation(string Key, string? Id, string? Group, IReadOnlyList<CatalogueField> Fields)
{
    /// <summary>How a page names the operation: its <c>operationId</c>, else its verb and path.</summary>
    public string Name => Id ?? Key;

    /// <summary>What the contract says of the operation, as written; none when it gives none, or when the document was kept before it was (EP-001-S18).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    /// <summary>
    /// The statuses of the responses the contract declares for it, as written (FR-503); none when nothing says them: a document
    /// kept before they were, an operation of an Events API.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Responses { get; init; }

    /// <summary>
    /// The accesses that open the operation, as the contract declares them (<c>http bearer</c>, FR-502): empty when it declares none,
    /// none when nothing says them: a document kept before they were, an operation of an Events API.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Security { get; init; }

    /// <summary>Whether the operation also opens without any of these accesses; not said by a document kept before it was.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool SecurityOptional { get; init; }

    /// <summary>Whether the last pass read what the contract says of each field (<see cref="CatalogueField.Meaning"/>); not said by a document kept before it was.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool MeaningsRead { get; init; }

    /// <summary>
    /// The parameters of its path and of its query whose type the contract combines from several schemas or types, which the client Kiota
    /// generates may type otherwise; none when there is none, or when the document was kept before it was said. Never part of
    /// a page: a field is served as the contract gives it.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? CombinedParameters { get; init; }

    /// <summary>
    /// Whether Microcks held an example of the operation at the last pass it answered, so that its mock answers a call; none when no pass
    /// could tell, or when the document was kept before it was said. Never part of a page: only the points of an API count it.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Mocked { get; init; }

    /// <summary>
    /// Whether Microcks held an example of the operation that a person reviewed and a merged pull request delivered, at the last pass
    /// that read both the journals of the deliveries whole and Microcks; none when no pass could, or when the document was kept before
    /// it was said. Never part of a page: only the points of an API count it.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Reviewed { get; init; }
}

/// <summary>
/// A field of an operation: its name (<c>billing.city</c> for a property of a property, <c>lines[].sku</c>
/// for one of the items of an array), where it is sent (<c>path</c>, <c>query</c>, <c>header</c> <c>body</c>, or
/// <c>response 201</c> for one of a response), its type, whether it is required, and the rules the contract gives it.
/// </summary>
public sealed record CatalogueField(string Name, string Place, CatalogueFieldType Type, bool Required, CatalogueFieldRules Rules)
{
    private const string OfItems = "[].";

    /// <summary>What else the contract says of the field; none when it says nothing, or when the document was kept before it was read.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CatalogueFieldMeaning? Meaning { get; init; }

    /// <summary>The same field, named in the item of the list that holds it (<c>id</c> for <c>[].id</c>); one that no list holds stays as it is.</summary>
    internal CatalogueField OfItsItem() => Name.StartsWith(OfItems, StringComparison.Ordinal) ? this with { Name = Name[OfItems.Length..] } : this;
}

/// <summary>
/// What the contract says of a field to whoever fills or reads it (P1.3), each as written and none when it says nothing: its
/// description, its default value and its example, which is no example a person reviewed, and whether it is deprecated.
/// </summary>
public sealed record CatalogueFieldMeaning
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Default { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Example { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Deprecated { get; init; }

    /// <summary>Its texts, those that may name what may not be read.</summary>
    internal IEnumerable<string?> Texts() => [Description, Default, Example];

    /// <summary>The same without its default value nor its example.</summary>
    internal CatalogueFieldMeaning WithoutValues() => this with { Default = null, Example = null };

    /// <summary>The same without the texts <paramref name="hidden"/> tells; none once nothing is left to say.</summary>
    internal CatalogueFieldMeaning? Without(Predicate<string> hidden)
    {
        string? Left(string? text) => text is not null && hidden(text) ? null : text;
        var left = this with { Description = Left(Description), Default = Left(Default), Example = Left(Example) };
        return left.Deprecated || left.Texts().Any(text => text is not null) ? left : null;
    }
}

/// <summary>
/// The type of a field as the contract declares it: its kind (<c>string</c>, <c>integer</c>, <c>number</c>, <c>boolean</c>,
/// <c>array</c>, <c>object</c>; none when the contract gives none), the kind of its items for an array, its format and its
/// unit (<c>x-unit</c>), each none when the contract gives none.
/// </summary>
public sealed record CatalogueFieldType(string? Kind, string? Items, string? Format, string? Unit);

/// <summary>
/// The rules the contract gives a field, each none when it gives none: its values (<c>enum</c>), its bounds as the contract
/// writes them (<c>minimum</c>, <c>maximum</c>, each exclusive or not), its lengths, its pattern, the number of its items.
/// </summary>
public sealed record CatalogueFieldRules(
    IReadOnlyList<string> Values,
    CatalogueBound? Minimum,
    CatalogueBound? Maximum,
    int? MinLength,
    int? MaxLength,
    string? Pattern,
    int? MinItems,
    int? MaxItems);

/// <summary>A bound of a number as the contract writes it (<c>99999999</c>, <c>0.01</c>), and whether it is exclusive.</summary>
public sealed record CatalogueBound(string Value, bool Exclusive);
