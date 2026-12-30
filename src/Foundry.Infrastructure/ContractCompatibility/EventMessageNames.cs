using System.Text.Json.Nodes;
using Foundry.Domain.Contract;
using Foundry.Infrastructure.AsyncApi;

namespace Foundry.Infrastructure.ContractCompatibility;

/// <summary>
/// The place of each message of a contract, found once on its side of a channel: by the name it gives itself, else by that of the
/// shared message it is, by its <c>messageId</c>, by its place in its channel, or by its rank alone (<c>#1</c>). Two
/// messages of one name on a side are told apart by their rank under this name.
/// </summary>
internal sealed class EventMessageNames(EventDocument document)
{
    private const string Shared = "#/components/messages/";

    private readonly HashSet<(FactPlace Side, object Message)> placed = [];
    private readonly Dictionary<FactPlace, int> taken = [];

    /// <summary>Where this message sits on this side; none when it is already there: several operations may carry it.</summary>
    internal FactPlace? Place(FactPlace side, JsonNode? written, string? place)
    {
        var message = (object?)document.References.Target(written) ?? EventReferences.Of(written) ?? string.Empty;
        if (!placed.Add((side, message)))
        {
            return null;
        }

        var name = NameOf(written) ?? place;
        return name is null ? side.Message("#" + Taken(side)) : Named(side, name);
    }

    /// <summary>Whether a message gives itself its name, or takes it from its traits.</summary>
    internal bool IsNamedByItself(JsonNode? written) => OwnNameOf(written) is not null;

    private FactPlace Named(FactPlace side, string name)
    {
        var place = side.Message(name);
        var rank = Taken(place);
        return rank == 1 ? place : side.Message(name + " #" + rank);
    }

    private int Taken(FactPlace place) => taken[place] = taken.GetValueOrDefault(place) + 1;

    private string? NameOf(JsonNode? written) =>
        OwnNameOf(written)
        ?? SharedNameOf(written)
        ?? EventDocument.Words(document.References.Target(written), "messageId")
        ?? LastNameOf(written);

    /// <summary>The last segment of the reference to this message, when it is one that names something.</summary>
    private static string? LastNameOf(JsonNode? written) =>
        EventReferences.Of(written) is not null && EventReferences.NameOf(written, string.Empty) is { Length: > 0 } last ? last : null;

    private string? OwnNameOf(JsonNode? written) =>
        document.WithTraits(written).Select(part => EventDocument.Words(part, "name")).FirstOrDefault(name => name is not null);

    /// <summary>The name of the last shared message the references of this one go through.</summary>
    private string? SharedNameOf(JsonNode? written)
    {
        string? shared = null;
        for (var links = 0; links < EventReferences.LongestChain && EventReferences.Of(written) is { } reference; links++)
        {
            shared = reference.StartsWith(Shared, StringComparison.Ordinal) ? EventReferences.NameOf(written, reference) : shared;
            written = document.References.At(reference);
        }

        return shared;
    }
}
