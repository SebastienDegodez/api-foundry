using Foundry.Application.Design.Published;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.AsyncApi;
using Foundry.Infrastructure.GraphQl;
using Foundry.Infrastructure.Grpc;
using Foundry.Infrastructure.ExampleCorrection;
using Foundry.Infrastructure.OpenApi;
using Foundry.Infrastructure.Yaml;
using Json.Schema;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// An edited value against the schema of the contract a proposal is designed from (E5.5). The contract is read as the
/// contract reader reads it, behind <see cref="ContractGuard"/>; the value, read as JSON or as a text when it is not wholly
/// JSON (as <see cref="YamlExampleCorrector"/> writes it), a header as the text it is sent as (<see cref="SentHeader"/>), is put in its root in the item's example, the request or response
/// body or the parameter, which is checked against the root's schema (<see cref="ValueSchema"/>, <see cref="ContractSchema"/>);
/// only what the validator finds at the edited value or under it counts, so a <c>oneOf</c> or an <c>allOf</c> holds the value
/// as it holds the whole example. An emptied value is <c>RequiredField</c> when the schema requires it, <c>EmptyValue</c>
/// otherwise. A contract that refers to another document is never followed: the value is refused as
/// <c>ExternalReference</c>. Without contract, or at a root the contract does not describe, a value that is not empty
/// conforms. A path the item's example cannot hold (past the end of a list, through a value that holds no member) is
/// refused as the correction would refuse it (<see cref="CorrectedPathNotWritableException"/>). A schema the validator cannot
/// build or evaluate (a pointer to nothing, a <c>pattern</c> that is no regular expression, a value nested deeper than it
/// reads) is <c>OutOfContract</c>, never a failure, never conforming. The last contracts read are kept with the schemas
/// built from them, the least recently used leaving first, so that a keystroke neither reads the contract nor builds a schema
/// again.
/// </summary>
internal sealed class ContractValueConformance : IValueConformance
{
    private const int ContractsKept = 16;
    private const string Required = "required";

    private static readonly Dictionary<string, ConformanceReason> Reasons = new(StringComparer.Ordinal)
    {
        ["enum"] = ConformanceReason.OutOfEnum,
        ["const"] = ConformanceReason.OutOfEnum,
        ["type"] = ConformanceReason.WrongType,
        ["minimum"] = ConformanceReason.BelowMinimum,
        ["exclusiveMinimum"] = ConformanceReason.BelowMinimum,
        ["maximum"] = ConformanceReason.AboveMaximum,
        ["exclusiveMaximum"] = ConformanceReason.AboveMaximum,
        ["minLength"] = ConformanceReason.TooShort,
        ["maxLength"] = ConformanceReason.TooLong,
        ["pattern"] = ConformanceReason.PatternMismatch,
        ["format"] = ConformanceReason.FormatMismatch,
    };

    private readonly RecentlyUsed<ReadContract> contracts = new(ContractsKept);

    public ConformanceFindings Judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit)
    {
        ArgumentNullException.ThrowIfNull(delivery);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(edit);
        var emptied = edit.Value.IsEmpty();
        var place = ValuePlace.Of(edit.Path.Text);
        var example = Example(delivery.Files(), key);
        if (example is not null && !Holds(example, ExampleSegment.Of(edit.Path.Text)))
        {
            throw new CorrectedPathNotWritableException(edit.Path.Text);
        }

        var contract = delivery.Contract is { } source ? contracts.Get(source.Content.Value, _ => ReadContract.Of(source)) : ReadContract.None;
        if (contract.LeavingReference is { } external)
        {
            return Found(ConformanceReason.ExternalReference, external);
        }

        var root = contract.Document is { } api && place is not null
            ? ValueSchema.Root(api, contract.OperationOf(key), place, Status(example))
            : null;
        if (root is null || place is null || contract.Schemas is null)
        {
            return emptied ? Found(ConformanceReason.EmptyValue, string.Empty) : ConformanceFindings.None();
        }

        if (emptied && place.IsRoot)
        {
            return Found(root.Required ? ConformanceReason.RequiredField : ConformanceReason.EmptyValue, string.Empty);
        }

        try
        {
            var value = emptied ? null : SentHeader.IsAt(edit.Path.Text) ? SentHeader.Judged(edit.Value.Text, root.Schema) : Value(edit.Value.Text);
            return Judged(contract.Schemas.Of(root.Schema), place, example, value, emptied);
        }
        catch (Exception unevaluable) when (unevaluable is RefResolutionException or JsonSchemaException or ArgumentException or JsonException)
        {
            return Found(ConformanceReason.OutOfContract, Unevaluable(unevaluable));
        }
    }

    /// <summary>What the validator finds at the edited value or under it, in the root of the example with the value in place.</summary>
    private static ConformanceFindings Judged(ContractSchema schema, ValuePlace place, JsonNode? example, JsonNode? value, bool emptied)
    {
        var document = Edited(place.RootOf(example), place, value, emptied);
        var errors = schema.Violations(document);
        if (emptied)
        {
            var required = errors.Any(error => error.Keyword == Required && place.IsParentOf(error.InstanceLocation)
                && schema.Missing(error, document).Contains(place.Member.Name ?? string.Empty));
            return Found(required ? ConformanceReason.RequiredField : ConformanceReason.EmptyValue, string.Empty);
        }

        return new ConformanceFindings([.. errors
            .Where(error => place.Holds(error.InstanceLocation))
            .SelectMany(error => Findings(error, place, schema, document, value))
            .Distinct()]);
    }

    /// <summary>What the validator could not do: follow a <c>$ref</c>, read a <c>pattern</c>, read a value that deep, or read the schema.</summary>
    private static string Unevaluable(Exception unevaluable) => unevaluable switch
    {
        RefResolutionException => "$ref",
        RegexParseException => "pattern",
        JsonException => "depth",
        _ => "schema",
    };

    /// <summary>
    /// Whether the correction can write a value at that path of the example (<see cref="YamlExampleCorrector"/>): every index
    /// within its list, every name into an object, an absent member read as an empty object.
    /// </summary>
    private static bool Holds(JsonNode example, IReadOnlyList<ExampleSegment> segments)
    {
        JsonNode? node = example;
        foreach (var segment in segments)
        {
            node = node switch
            {
                JsonArray items when segment.IsIndex && segment.Index < items.Count => items[segment.Index] ?? JsonValue.Create(false),
                JsonObject members when !segment.IsIndex => members.TryGetPropertyValue(segment.Name!, out var child) ? child ?? JsonValue.Create(false) : new JsonObject(),
                _ => null,
            };
            if (node is null)
            {
                return false;
            }
        }

        return segments.Count > 0;
    }

    /// <summary>
    /// One error at the edited value or under it, as findings: its keyword named by a reason, its detail what the schema
    /// allows; an error under the value (an object typed as JSON) names where (<c>email</c>). A keyword without a reason of its
    /// own is <c>OutOfContract</c>, with the keyword as detail, never the validator's English text.
    /// </summary>
    private static IEnumerable<ConformanceFinding> Findings(SchemaError error, ValuePlace place, ContractSchema schema, JsonNode? document, JsonNode? value)
    {
        var below = place.Below(error.InstanceLocation, value);
        if (error.Keyword == Required)
        {
            return schema.Missing(error, document)
                .Select(name => new ConformanceFinding(ConformanceReason.RequiredField, string.Empty, below.Length == 0 ? name : below + "." + name));
        }

        return Reasons.TryGetValue(error.Keyword, out var reason)
            ? [new ConformanceFinding(reason, schema.Allowed(error), below)]
            : [new ConformanceFinding(ConformanceReason.OutOfContract, error.Keyword, below)];
    }

    /// <summary>The root of the example with the edited value in place; the member taken out when the field is emptied.</summary>
    private static JsonNode? Edited(JsonNode? root, ValuePlace place, JsonNode? value, bool emptied)
    {
        if (place.IsRoot)
        {
            return value;
        }

        var copy = root is JsonObject or JsonArray ? root.DeepClone() : new JsonObject();
        var parent = copy;
        for (var index = 0; index < place.Inside.Count - 1; index++)
        {
            parent = Child(parent, place.Inside[index], place.Inside[index + 1].IsIndex);
        }

        Put(parent, place.Member, value, emptied);
        return copy;
    }

    /// <summary>The container a step leads into, created a list or an object when absent.</summary>
    private static JsonNode Child(JsonNode parent, ExampleSegment segment, bool list)
    {
        var existing = parent switch
        {
            JsonArray items when segment.IsIndex && segment.Index < items.Count => items[segment.Index],
            JsonObject members when !segment.IsIndex => members[segment.Name!],
            _ => null,
        };
        if (existing is JsonObject or JsonArray)
        {
            return existing;
        }

        JsonNode created = list ? new JsonArray() : new JsonObject();
        Put(parent, segment, created, false);
        return created;
    }

    /// <summary>Puts the value at the step; a list is filled with nulls up to its index, within the bounds of a list an example could hold.</summary>
    private static void Put(JsonNode parent, ExampleSegment segment, JsonNode? value, bool remove)
    {
        if (parent is JsonArray items && segment.IsIndex && segment.Index <= items.Count + ReadingLimits.Depth)
        {
            while (items.Count <= segment.Index)
            {
                items.Add(null);
            }

            items[segment.Index] = value;
            return;
        }

        if (parent is JsonObject members && !segment.IsIndex)
        {
            if (remove)
            {
                members.Remove(segment.Name!);
                return;
            }

            members[segment.Name!] = value;
        }
    }

    /// <summary>The value as JSON (<c>0.10</c>, <c>"XL"</c>, <c>null</c>); a text when it is not wholly JSON.</summary>
    private static JsonNode? Value(string text)
    {
        try
        {
            return JsonNode.Parse(text, documentOptions: JsonAsYaml.Reading);
        }
        catch (JsonException)
        {
            return JsonValue.Create(text);
        }
    }

    /// <summary>The status of the item's example, when it tells one.</summary>
    private static string? Status(JsonNode? example) =>
        Member(Member(example, "response"), "status") is JsonValue status && status.ToString().Trim() is { Length: > 0 } code ? code : null;

    /// <summary>The item's example (<c>operations.&lt;operation&gt;.&lt;item name&gt;</c>) in the first file that holds it.</summary>
    private static JsonNode? Example(ProposedFiles files, ReviewItemKey key) =>
        files.Select(file => Member(Member(Member(YamlDocument.Read(file.Content).Tree, "operations"), key.Operation.InExamplesFile()), key.ItemName.Value))
            .FirstOrDefault(example => example is JsonObject);

    private static JsonNode? Member(JsonNode? node, string name) => (node as JsonObject)?[name];

    private static ConformanceFindings Found(ConformanceReason reason, string detail) => new([new ConformanceFinding(reason, detail)]);

    /// <summary>A contract as read: the schemas of its document, or the reference to another document for which it was refused.</summary>
    private sealed record ReadContract(OpenApiDocument? Document, string? LeavingReference)
    {
        /// <summary>The messages of a contract of events, each told as a request of the document.</summary>
        private TranslatedEvents? Events { get; init; }

        /// <summary>The queries and the mutations of a GraphQL schema, each told as a request of the document.</summary>
        private TranslatedGraphQl? GraphQl { get; init; }

        /// <summary>The methods of a gRPC service, each told as a request of the document.</summary>
        private TranslatedGrpc? Grpc { get; init; }

        /// <summary>The operation of the document an item is an example of: for a message, a query or a method, the request that stands for it.</summary>
        internal string OperationOf(ReviewItemKey key) =>
            GraphQl is not null ? GraphQl.RequestOf(key.Operation) ?? string.Empty
            : Grpc is not null ? TranslatedGrpc.RequestOf(key.Operation.Value)
            : Events is null ? key.Operation.Value : Events.MessageOf(key.Operation.Value, key.ItemName.Value)?.Request ?? string.Empty;

        /// <summary>The schemas built from the document, kept with it.</summary>
        internal ContractSchemas? Schemas { get; } = Document is null ? null : new ContractSchemas(Document);

        internal static readonly ReadContract None = new(null, null);

        /// <summary>None for a schema too large, which no proposal comes from since it is refused at the generation: it is then read as no contract.</summary>
        private static TranslatedGraphQl? GraphQlOf(SourceContract source)
        {
            try
            {
                return TranslatedGraphQl.Of(source.Content.Value);
            }
            catch (GraphQlSchemaTooLargeException)
            {
                return null;
            }
        }

        internal static ReadContract Of(SourceContract source)
        {
            var events = TranslatedEvents.Of(source.Content.Value);
            var graphQl = events is null ? GraphQlOf(source) : null;
            var grpc = events is null && graphQl is null ? TranslatedGrpc.Of(source.Content.Value) : null;
            var document = new ContractDocument(source.Path.Value, events?.OpenApi ?? graphQl?.Checks ?? grpc?.Checks() ?? source.Content.Value);
            try
            {
                return new ReadContract(OpenApiContractReader.Parsed(document, ContractGuard.Guarded(document)), null) { Events = events, GraphQl = graphQl, Grpc = grpc };
            }
            catch (ContractNotSupportedException)
            {
                return new ReadContract(null, ContractGuard.ReferenceLeaving(source.Content.Value));
            }
        }
    }
}
