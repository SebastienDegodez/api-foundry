namespace Foundry.Domain.Access;

/// <summary>Refusal: the personal token was revoked (A6.4), by its person or by an administrator.</summary>
public sealed class PersonalTokenRevokedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PersonalTokenRevoked";
}
