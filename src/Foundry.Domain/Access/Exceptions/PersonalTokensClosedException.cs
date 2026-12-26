namespace Foundry.Domain.Access;

/// <summary>Refusal: the administrators of the instance closed the personal tokens (A6.2): none serves and none is created until they open them again.</summary>
public sealed class PersonalTokensClosedException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PersonalTokensClosed";
}
