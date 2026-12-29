using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>What Foundry knows of a channel.</summary>
public enum ChannelReading
{
    /// <summary>The channel is described.</summary>
    Read,

    /// <summary>Its description waits for the next pass: the last one was made before Foundry read the channels.</summary>
    Awaited,

    /// <summary>Microcks holds no contract of the API, or one Foundry cannot read.</summary>
    Unreadable,

    /// <summary>The contract does not describe this operation, though Microcks serves it.</summary>
    Undescribed,

    /// <summary>The contract describes more than Foundry reads: this channel is left out.</summary>
    TooLarge,
}

/// <summary>
/// The page of a channel of an Events API as the last pass kept it: what Foundry could read of it, the channel, none unless it is read, and
/// the servers it is on.
/// </summary>
public sealed record EventChannelViewModel(ApiIdentity Api, string Operation, ChannelReading Reading, CatalogueChannel? Channel, IReadOnlyList<CatalogueServer> Servers)
{
    /// <summary>The mock of the channel, whatever Foundry could read of its contract; none until a pass keeps it.</summary>
    public EventMockViewModel? Mock { get; init; }

    /// <summary>The address of the operation in the console of Microcks; none when Foundry knows none.</summary>
    public string? MicrocksUrl { get; init; }

    internal static EventChannelViewModel Of(ApiIdentity api, string operation, CatalogueChannels? kept)
    {
        return kept switch
        {
            null => Without(ChannelReading.Awaited),
            { Readable: false } => Without(ChannelReading.Unreadable),
            _ => kept.Channels.FirstOrDefault(channel => channel.Operation == operation) switch
            {
                null => Without(ChannelReading.Undescribed),
                { TooLarge: true } => Without(ChannelReading.TooLarge),
                var channel => new EventChannelViewModel(
                    api, operation, ChannelReading.Read, channel with { Messages = [.. channel.Messages.Select(message => message.OnItsPage())] }, kept.ServersOf(channel)),
            },
        };

        EventChannelViewModel Without(ChannelReading reading) => new(api, operation, reading, null, []);
    }
}
