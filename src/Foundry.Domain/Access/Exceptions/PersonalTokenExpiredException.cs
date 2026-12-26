namespace Foundry.Domain.Access;

/// <summary>Refusal: the last day of the personal token is over (A6.1).</summary>
public sealed class PersonalTokenExpiredException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PersonalTokenExpired";
}
