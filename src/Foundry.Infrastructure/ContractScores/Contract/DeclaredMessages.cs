using System.Text.Json.Nodes;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractScores.Contract;

/// <summary>
/// The messages of an AsyncAPI document, each with what the contract says of it, itself or by its traits (<see cref="MessageExamples"/>,
/// <see cref="DeclaredIdentity"/>).
/// </summary>
internal static class DeclaredMessages
{
    internal static IReadOnlyList<EventMessage> Of(EventDocument document, DeclaredRoutes routes, CancellationToken cancellationToken)
    {
        List<IReadOnlyList<JsonNode>> parts = [.. routes.Messages.Select(message => document.WithTraits(message.Node))];
        var shown = new MessageExamples(document, cancellationToken).AreIn(parts);
        var identity = new DeclaredIdentity(document.References);
        return [.. routes.Messages.Select((message, index) => new EventMessage(message.Place, Traits(document, parts[index], shown[index], identity).ToHashSet()))];
    }

    private static IEnumerable<MessageTrait> Traits(EventDocument document, IReadOnlyList<JsonNode> parts, bool shown, DeclaredIdentity identity)
    {
        (MessageTrait Trait, Func<bool> Told)[] traits =
        [
            (MessageTrait.Explained, () => Says(parts, "name", "title") && Says(parts, "summary", "description")),
            (MessageTrait.Content, () => parts.Any(part => MessageSchema.OfContent(part, document.References).SaysSomething(document.References))),
            (MessageTrait.Example, () => shown),
            (MessageTrait.Format, () => Says([.. parts, document.Root], "contentType", "defaultContentType")),
            (MessageTrait.Correlation, () => parts.Any(part => EventDocument.Words(document.References.Target(EventDocument.Member(part, "correlationId")), "location") is not null)),
            (MessageTrait.Identifier, () => parts.Any(identity.IsIn)),
        ];
        return traits.Where(trait => trait.Told()).Select(trait => trait.Trait);
    }

    /// <summary>Whether one of these parts writes one of these texts.</summary>
    private static bool Says(IEnumerable<JsonNode> parts, params string[] names) => parts.Any(part => names.Any(name => EventDocument.Words(part, name) is not null));
}
