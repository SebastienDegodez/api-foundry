using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// One side of a channel of an Events API, as <c>diff.classifier v1</c> names it in place of an operation: its direction, from the side of
/// the API (<c>sends</c>, <c>receives</c>, or <c>unsaid</c> when the contract does not say), and its address.
/// </summary>
public sealed record ChannelSide(string Direction, string Address)
{
    /// <summary>The side this key names (<c>SEND orders/created</c>); none for the operation of a REST API.</summary>
    public static ChannelSide? Of(OperationKey key) => key.Value.Split(' ', 2) switch
    {
        ["SEND", var address] => new ChannelSide("sends", address),
        ["RECEIVE", var address] => new ChannelSide("receives", address),
        ["CHANNEL", var address] => new ChannelSide("unsaid", address),
        _ => null,
    };
}
