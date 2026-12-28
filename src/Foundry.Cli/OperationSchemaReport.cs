using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;

namespace Foundry.Cli;

/// <summary>
/// What an operation takes and gives (P5.3), as the document <c>foundry call --schema</c> writes. Its shape is the published schema
/// <c>schemas/operation-schema.v1.json</c>: every key of the document at each description, null when it has nothing to say, and none removed nor
/// renamed without another <see cref="SchemaVersion"/>. A field says only what the contract says of it, so that an agent reads no list
/// of absent rules.
/// </summary>
internal sealed record OperationSchemaReport(string Outcome, string Api, [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? Operation)
{
    /// <summary>The outcome of a description.</summary>
    public const string Described = "described";

    [JsonPropertyOrder(-1)]
    public int SchemaVersion { get; } = 1;

    /// <summary>The version in force, whose contract is described; none without a description.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? Version { get; init; }

    /// <summary>The verb and the path of the operation.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? Key { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? Description { get; init; }

    /// <summary>How a call of it is typed (<see cref="CallUsage"/>); none when no call takes it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? Usage { get; init; }

    /// <summary>The option a call of it needs outside the mock, none for a reading (FR-506).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public string? WriteOption { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public IReadOnlyList<FieldReport>? Inputs { get; init; }

    /// <summary>The responses of a success; none when Foundry does not know them, which <see cref="Notices"/> says.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public IReadOnlyList<ResponseReport>? Outputs { get; init; }

    /// <summary>The responses of an error, empty when the contract declares none; none when Foundry does not know them.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public IReadOnlyList<ResponseReport>? Errors { get; init; }

    /// <summary>What Foundry does not know of the operation; none when it knows all the contract says.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public IReadOnlyList<CallNoticeReport>? Notices { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public CallRefusalReport? Refusal { get; init; }

    public static OperationSchemaReport Of(string api, string operation, DescribedOperationViewModel described, string? usage, IReadOnlyList<CallNoticeReport>? notices) =>
        new(Described, api, operation)
        {
            Version = described.Version.Value,
            Key = described.Key.Value,
            Description = described.Description,
            Usage = usage,
            WriteOption = described.Writes ? CommandModel.AllowWrite : null,
            Inputs = [.. described.Inputs.Select(FieldReport.Of)],
            Outputs = described.Outputs is { } outputs ? [.. outputs.Select(ResponseReport.Of)] : null,
            Errors = described.Errors is { } errors ? [.. errors.Select(ResponseReport.Of)] : null,
            Notices = notices,
        };

    public static OperationSchemaReport Refused(string api, string? operation, bool usage, CallRefusalReport refusal) =>
        new(usage ? CallReport.UsageError : CallReport.Unavailable, api, operation) { Refusal = refusal };

    /// <summary>The document, on one line of ASCII, as the one of <see cref="CallReport"/>.</summary>
    public string Document() => JsonSerializer.Serialize(this, OperationSchemaJson.Default.OperationSchemaReport) + "\n";
}

/// <summary>
/// A field as the contract declares it: its name (<c>billing.city</c>, <c>lines[].sku</c>), whether it is required, its type, and each
/// rule and text the contract gives it, left out when it gives none.
/// </summary>
internal sealed record FieldReport(string Name, bool Required)
{
    /// <summary>Where a field of the request goes: <c>path</c>, <c>query</c>, <c>header</c>, <c>cookie</c>, <c>body</c>; left out for one of a response.</summary>
    public string? Place { get; init; }

    /// <summary>How a call types a field of the request (<see cref="CallUsage.ArgumentOf"/>); left out when a call does not type it itself.</summary>
    public string? Argument { get; init; }

    public string? Type { get; init; }

    /// <summary>The kind of the items of an array.</summary>
    public string? Items { get; init; }

    public string? Format { get; init; }

    public string? Unit { get; init; }

    /// <summary>The only values the contract admits.</summary>
    public IReadOnlyList<string>? Values { get; init; }

    public CatalogueBound? Minimum { get; init; }

    public CatalogueBound? Maximum { get; init; }

    public int? MinLength { get; init; }

    public int? MaxLength { get; init; }

    public string? Pattern { get; init; }

    public int? MinItems { get; init; }

    public int? MaxItems { get; init; }

    /// <summary>What the contract says of the field, a rule it only writes as a text included.</summary>
    public string? Description { get; init; }

    public string? Default { get; init; }

    public string? Example { get; init; }

    public bool? Deprecated { get; init; }

    /// <summary>A field of the request.</summary>
    public static FieldReport Of(DescribedInputViewModel input) =>
        Of(input.Field) with { Place = input.Field.Place, Argument = input.Typed ? CallUsage.ArgumentOf(input.Field) : null };

    public static FieldReport Of(CatalogueField field) => new(field.Name, field.Required)
    {
        Type = field.Type.Kind,
        Items = field.Type.Items,
        Format = field.Type.Format,
        Unit = field.Type.Unit,
        Values = field.Rules.Values.Count == 0 ? null : field.Rules.Values,
        Minimum = field.Rules.Minimum,
        Maximum = field.Rules.Maximum,
        MinLength = field.Rules.MinLength,
        MaxLength = field.Rules.MaxLength,
        Pattern = field.Rules.Pattern,
        MinItems = field.Rules.MinItems,
        MaxItems = field.Rules.MaxItems,
        Description = field.Meaning?.Description,
        Default = field.Meaning?.Default,
        Example = field.Meaning?.Example,
        Deprecated = field.Meaning is { Deprecated: true } ? true : null,
    };
}

/// <summary>
/// A response the contract declares: its status as written (<c>422</c>, <c>4XX</c>, <c>default</c>), whether Foundry could read its content,
/// whether it declares a content, the type of that content, left out when the contract gives none, and its fields, those of one item when it is a list.
/// </summary>
internal sealed record ResponseReport(string Status, bool Readable, IReadOnlyList<FieldReport> Fields)
{
    /// <summary>Whether the response carries a content, whatever the contract says of its type; left out when Foundry could not read it.</summary>
    public bool? Content { get; init; }

    public string? Description { get; init; }

    public string? Type { get; init; }

    /// <summary>The kind of the items of a list.</summary>
    public string? Items { get; init; }

    public string? Format { get; init; }

    public string? Unit { get; init; }

    public static ResponseReport Of(OperationAnswerViewModel answer) => new(answer.Status, answer.Readable, [.. answer.Fields.Select(FieldReport.Of)])
    {
        Content = answer.Readable ? answer.Type is not null : null,
        Description = answer.Description,
        Type = answer.Type?.Kind,
        Items = answer.Type?.Items,
        Format = answer.Type?.Format,
        Unit = answer.Type?.Unit,
    };
}

/// <summary>The JSON of the description, generated at build time (Native AOT, no reflection): what is null is left out, but the keys of the document.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(OperationSchemaReport))]
internal sealed partial class OperationSchemaJson : JsonSerializerContext;
