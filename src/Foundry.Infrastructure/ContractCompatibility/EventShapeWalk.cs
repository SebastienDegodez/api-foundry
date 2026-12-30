using System.Text.Json.Nodes;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;
using Foundry.Infrastructure.AsyncApi;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// One reading of the shape of an AsyncAPI document, the same for both versions of AsyncAPI: each side of each channel, its messages, the
/// fields of their content and their headers, each read as a schema of an OpenAPI contract is (<see cref="SchemaShape"/>). What Foundry does
/// not compare is a fact of its own: a content in another language than JSON Schema, a part another file holds or no part holds, a
/// channel without direction. A channel is a fact whether its direction is said or not: removed, it breaks either side.
/// </summary>
internal sealed class EventShapeWalk
{
    private const string Payload = "payload";
    private const string Header = "header";

    private readonly EventDocument document;
    private readonly ShapeSheet facts;
    private readonly SchemaNodes nodes;
    private readonly SchemaShape schemas;
    private readonly EventMessageNames names;
    private readonly HashSet<FactPlace> headers = [];
    private readonly ToldOnce<JsonNode, string?> digests;
    private readonly Dictionary<string, YamlNode?> targets = new(StringComparer.Ordinal);

    internal EventShapeWalk(EventDocument document, ShapeBudget budget)
    {
        this.document = document;
        facts = new ShapeSheet(budget);
        nodes = new SchemaNodes(document.References);
        names = new EventMessageNames(document);
        digests = new ToldOnce<JsonNode, string?>(content => new ContentDigest(document.References, facts.Step).Of(content));
        schemas = new SchemaShape(new ShapeNodes(), facts, new SchemaReferences(
            schema => ShapeNodes.Text((schema as YamlMapping)?.Value("$ref")),
            TargetOf,
            reference => new Facet(FacetKind.Elsewhere, reference)));
    }

    /// <summary>The part of the contract a reference names, read once.</summary>
    private YamlNode? TargetOf(string reference)
    {
        if (!targets.TryGetValue(reference, out var target))
        {
            target = nodes.Of(document.References.At(reference));
            targets[reference] = target;
        }

        return target;
    }

    /// <summary>The place of the side of the channel an operation is on, the same in both versions of AsyncAPI.</summary>
    internal static FactPlace SideOf(EventOperation operation)
    {
        var address = operation.Address ?? operation.ChannelName;
        if (!operation.IsSaid)
        {
            return FactPlace.OfUnsaid(address);
        }

        return operation.Direction is ChannelDirection.Sends ? FactPlace.OfSent(address) : FactPlace.OfReceived(address);
    }

    internal ShapeFacts Facts()
    {
        var operations = new EventOperations(document);
        foreach (var operation in operations.All())
        {
            Operation(SideOf(operation), operation);
        }

        foreach (var address in operations.ChannelsWithoutOperation())
        {
            Unsaid(FactPlace.OfUnsaid(address));
        }

        // The headers are a list of fields: whether they are declared at all, or as an object, changes nothing for anyone.
        return new ShapeFacts(facts.Facts.Where(fact => fact.Facet.Kind.NotCompared || !headers.Contains(fact.Place)));
    }

    private void Operation(FactPlace side, EventOperation operation)
    {
        if (operation.Direction is ChannelDirection.Unsaid)
        {
            Unsaid(side);
            return;
        }

        facts.Add(side, FacetKind.Channel);
        if (operation.Unresolved)
        {
            facts.Add(side, FacetKind.Elsewhere);
            return;
        }

        foreach (var (written, place) in operation.Messages())
        {
            facts.Step(1);
            Message(names.Place(side, written, place), written);
        }
    }

    /// <summary>A channel the contract holds without saying whether the API sends or receives there.</summary>
    private void Unsaid(FactPlace channel)
    {
        facts.Add(channel, FacetKind.Channel);
        facts.Add(channel, FacetKind.Unsaid);
    }

    private void Message(FactPlace? place, JsonNode? written)
    {
        if (place is null)
        {
            return;
        }

        facts.Add(place, FacetKind.Message);
        facts.Add(new ShapeFact(place, new Facet(FacetKind.Edition, document.IsThird ? "3" : "2")));
        if (names.IsNamedByItself(written))
        {
            facts.Add(place, FacetKind.OwnName);
        }

        if (document.References.IsUnresolved(written))
        {
            facts.Add(new ShapeFact(place, new Facet(FacetKind.Elsewhere, EventReferences.Of(written)!)));
            return;
        }

        var parts = document.WithTraits(written);
        facts.Step(parts.Count);
        if (parts.FirstOrDefault(part => EventDocument.Member(part, Payload) is not null) is { } declaring)
        {
            Content(place.Then(Payload), MessageSchema.OfContent(declaring, document.References), EventDocument.Member(declaring, Payload)!);
        }

        Headers(place.Then(Header), parts, document.HasTraitElsewhere(written));
    }

    /// <summary>The content of a message: required, since one cannot send the message without it.</summary>
    private void Content(FactPlace place, MessageSchema schema, JsonNode written)
    {
        facts.Add(place, FacetKind.Body);
        facts.Add(place, FacetKind.Required);
        Schema(place, schema, written);
    }

    /// <summary>The headers the message and its traits declare; a trait of another document may declare others.</summary>
    private void Headers(FactPlace place, IReadOnlyList<JsonNode> parts, bool traitElsewhere)
    {
        headers.Add(place);
        foreach (var part in parts.Where(part => EventDocument.Member(part, "headers") is not null))
        {
            Schema(place, MessageSchema.OfHeaders(part, document.References), EventDocument.Member(part, "headers")!);
        }

        if (traitElsewhere)
        {
            facts.Add(place, FacetKind.Elsewhere);
        }
    }

    private void Schema(FactPlace place, MessageSchema schema, JsonNode written)
    {
        if (document.References.IsUnresolved(written))
        {
            facts.Add(new ShapeFact(place, new Facet(FacetKind.Elsewhere, EventReferences.Of(written)!)));
            return;
        }

        if (schema.Language is SchemaLanguage.Json)
        {
            // The reference is kept as written, so that a schema wrapped in a oneOf is known by its name.
            schemas.Describe(place, nodes.Of(ReferenceEquals(document.References.Target(written), schema.Node) ? written : schema.Node));
            return;
        }

        facts.Add(new ShapeFact(place, new Facet(FacetKind.Format, MessageWalk.LanguageOf(schema))));
        if (document.References.Target(schema.Node) is { } content && digests.Of(content) is { } digest)
        {
            facts.Add(new ShapeFact(place, new Facet(FacetKind.Written, digest)));
        }
    }
}
