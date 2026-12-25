namespace Foundry.Application.Access;

/// <summary>
/// Refusal: a request to join a team space carries the address of the person, as a role given by name, and the identity provider does not say
/// that it verified it (A2.10): one it leaves unsaid is not.
/// </summary>
public sealed class AddressNotVerifiedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AddressNotVerified";
}
