namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: the delivery channel of a team setup is not one Foundry knows (E1.1).</summary>
public sealed class DeliveryChannelNotSupportedException(string value) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "DeliveryChannelNotSupported";

    /// <summary>The channel as written.</summary>
    public string Value { get; } = value;
}
