namespace Foundry.Domain.TeamContext;

/// <summary>Refusal: the Microcks address of a team setup is not an HTTP(S) address with a host, or its service account is blank (E1.1).</summary>
public sealed class MicrocksAddressInvalidException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "MicrocksAddressInvalid";
}
