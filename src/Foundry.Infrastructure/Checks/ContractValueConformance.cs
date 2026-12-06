using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.ExampleCorrection;
using Foundry.Infrastructure.OpenApi;
using Microsoft.OpenApi;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// An edited value against the schema of the contract a proposal is designed from (E5.5). The contract is read as the
/// contract reader reads it, behind <see cref="ContractGuard"/>; the value, read as JSON or as a text when it is not wholly
/// JSON (as <see cref="YamlExampleCorrector"/> writes it), is put in its root in the item's example, the request or response
/// body or the parameter, which is checked against the root's schema (<see cref="ValueSchema"/>, <see cref="ContractSchema"/>);
/// only what the validator finds at the edited value or under it counts, so a <c>oneOf</c> or an <c>allOf</c> holds the value
/// as it holds the whole example. An emptied value is <c>RequiredField</c> when the schema requires it, <c>EmptyValue</c>
/// otherwise. A contract that refers to another document is never followed: the value is refused as
/// <c>ExternalReference</c>. Without contract, or at a root the contract does not describe, a value that is not empty
/// conforms. The last contracts read are kept, so that a keystroke does not read the contract again.
/// </summary>
public sealed class ContractValueConformance : IValueConformance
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

    private readonly Dictionary<string, ReadContract> contracts = new(StringComparer.Ordinal);
    private readonly Queue<string> readOrder = new();
    private readonly Lock gate = new();

    public ConformanceFindings Judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit)
    {
        ArgumentNullException.ThrowIfNull(delivery);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(edit);
        var emptied = edit.Value.IsEmpty();
        var place = ValuePlace.Of(edit.Path.Text);
        var example = Example(delivery.Files(), key);
        var contract = delivery.Contract is { } source ? Read(source) : ReadContract.None;
        if (contract.LeavingReference is { } external)
        {
            return Found(ConformanceReason.ExternalReference, external);
        }

        var root = contract.Document is { } api && place is not null
            ? ValueSchema.Root(api, key.Operation.Value, place, Status(example))
            : null;
        if (root is null || place is null || contract.Document is null)
        {
            return emptied ? Found(ConformanceReason.EmptyValue, string.Empty) : ConformanceFindings.None();
        }

        if (emptied && place.IsRoot)
        {
            return Found(root.Required ? ConformanceReason.RequiredField : ConformanceReason.EmptyValue, string.Empty);
        }

        var schema = ContractSchema.Of(contract.Document, root.Schema);
        var value = emptied ? null : Value(edit.Value.Text);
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
            return JsonNode.Parse(text, documentOptions: new JsonDocumentOptions { MaxDepth = ReadingLimits.Depth });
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
        files.Select(file => Member(Member(Member(YamlDocument.Read(file.Content).Tree, "operations"), key.Operation.Value), key.ItemName.Value))
            .FirstOrDefault(example => example is JsonObject);

    private static JsonNode? Member(JsonNode? node, string name) => (node as JsonObject)?[name];

    private ReadContract Read(SourceContract source)
    {
        var content = source.Content.Value;
        lock (gate)
        {
            if (contracts.TryGetValue(content, out var kept))
            {
                return kept;
            }
        }

        var read = ReadContract.Of(source);
        lock (gate)
        {
            if (contracts.TryAdd(content, read))
            {
                readOrder.Enqueue(content);
                if (readOrder.Count > ContractsKept)
                {
                    contracts.Remove(readOrder.Dequeue());
                }
            }
        }

        return read;
    }

    private static ConformanceFindings Found(ConformanceReason reason, string detail) => new([new ConformanceFinding(reason, detail)]);

    /// <summary>A contract as read: its document, or the reference to another document for which it was refused.</summary>
    private sealed record ReadContract(OpenApiDocument? Document, string? LeavingReference)
    {
        internal static readonly ReadContract None = new(null, null);

        internal static ReadContract Of(SourceContract source)
        {
            var document = new ContractDocument(source.Path.Value, source.Content.Value);
            try
            {
                return new ReadContract(OpenApiContractReader.Parsed(document, ContractGuard.Guarded(document)), null);
            }
            catch (ContractNotSupportedException)
            {
                return new ReadContract(null, ContractGuard.ReferenceLeaving(source.Content.Value));
            }
        }
    }
}
