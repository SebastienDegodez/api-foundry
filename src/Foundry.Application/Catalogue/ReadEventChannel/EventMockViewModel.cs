using System.Text.Json.Serialization;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The mock of a channel as the last pass kept it (FR-104, FR-105): whether Microcks sends its messages, else why not; every how many
/// seconds, none unless it does; where to listen, nothing when it does not; the examples it holds, and how many Foundry left out.
/// </summary>
public sealed record EventMockViewModel(
    EventMockStanding Standing, int? EverySeconds, IReadOnlyList<EventMockTargetViewModel> Targets, IReadOnlyList<EventExampleViewModel> Examples, int LeftOut)
{
    /// <summary>How many destinations over each protocol Foundry left out, beyond what a page can show.</summary>
    public int DestinationsLeftOut { get; init; }

    /// <summary>None when the last pass kept no mock of this operation.</summary>
    internal static EventMockViewModel? Of(CatalogueEntry entry, string operation, CatalogueChannels? kept, MicrocksPage? console)
    {
        if (kept?.Mocks is not { } mocks || mocks.Operations.FirstOrDefault(mock => mock.Operation == operation) is not { } mock)
        {
            return null;
        }

        var messages = kept.Channels.FirstOrDefault(channel => channel.Operation == operation)?.Messages ?? [];
        ExampleOfOperation Named(CatalogueEventExample example) => new(new OperationKey(operation), example.Name);
        var examples = mock.Examples.Select(example => new EventExampleViewModel(example.Name, PlaceOf(example, messages, entry.Examples.HasReviewed(Named(example))), example.Headers, example.Content)
        {
            OfContract = example.OfContract,
            Reviewed = entry.Examples.HasReviewed(Named(example)),
            ReadableByAgents = entry.Examples.AreReadableByAgents(Named(example), otherwise: example.OfContract),
            MicrocksUrl = console?.Showing(example.Name).Value,
        });
        var api = entry.Api.Identity;
        var sent = mock.Sent();
        var standing = sent.StandingWith(mocks.Sender(), api);
        return standing is EventMockStanding.Sent or EventMockStanding.Unconfirmed
            ? new EventMockViewModel(
                standing, standing == EventMockStanding.Sent ? mock.EverySeconds : null, [.. sent.Routes.Of(api).Select(target => EventMockTargetViewModel.Of(target, mocks))], [.. examples], mock.LeftOut)
            {
                DestinationsLeftOut = mock.ChannelsLeftOut,
            }
            : new EventMockViewModel(standing, null, [], [.. examples], mock.LeftOut);
    }

    /// <summary>
    /// The place of the message of an example: the only one there is, else the one alone to name it in the contract that gives it, or the one
    /// whose name starts the one of an example delivered through Foundry, which names it so (E1.11).
    /// </summary>
    private static int? PlaceOf(CatalogueEventExample example, IReadOnlyList<CatalogueMessage> messages, bool delivered)
    {
        if (messages.Count == 1)
        {
            return 0;
        }

        var naming = messages.Index().Where(message => example.OfContract && message.Item.ExampleNames?.Contains(example.Name) == true).Select(message => (int?)message.Index).ToList();
        if (naming.Count != 0 || example.OfContract || !delivered)
        {
            return naming.Count == 1 ? naming[0] : null;
        }

        return messages.Index()
            .Where(message => message.Item.Name is { Length: > 0 } name && example.Name.StartsWith(name + " ", StringComparison.Ordinal))
            .OrderByDescending(message => message.Item.Name!.Length)
            .Select(message => (int?)message.Index)
            .FirstOrDefault();
    }
}

/// <summary>
/// Where to listen over one protocol, named as Microcks writes it (<c>KAFKA</c>): whether Microcks sends over it as shipped, else it does not
/// tell, the address of the broker, none when Microcks does not tell it, and the destinations on it.
/// </summary>
public sealed record EventMockTargetViewModel(string Protocol, bool Confirmed, string? Broker, IReadOnlyList<string> Destinations)
{
    internal static EventMockTargetViewModel Of(EventMockTarget target, CatalogueEventMocks mocks) =>
        new(target.Protocol, target.Confirmed, mocks.BrokerOf(target.Protocol), [.. target.Destinations.Select(destination => destination.Value)]);
}

/// <summary>
/// An example of a message: its name, the place of its message among those of the channel, from zero, none when neither Microcks nor the
/// contract tells it, its headers and its content as Microcks holds them.
/// </summary>
public sealed record EventExampleViewModel(string Name, int? Message, IReadOnlyList<CatalogueEventHeader> Headers, string Content)
{
    /// <summary>Whether the contract itself gives it, rather than another file imported beside it.</summary>
    public bool OfContract { get; init; }

    /// <summary>Whether a person reviewed it in Foundry before it was delivered, as for a REST API.</summary>
    public bool Reviewed { get; init; }

    /// <summary>Its address in the console of Microcks; none when Foundry knows none.</summary>
    public string? MicrocksUrl { get; init; }

    /// <summary>
    /// Whether an agent may read its headers and its content (NFR-02): as the domain decides it for an example delivered through Foundry; for any
    /// other, only when the contract itself gives it. The Markdown follows it; the page, read by a person, does not carry it.
    /// </summary>
    [JsonIgnore]
    public bool ReadableByAgents { get; init; }
}
