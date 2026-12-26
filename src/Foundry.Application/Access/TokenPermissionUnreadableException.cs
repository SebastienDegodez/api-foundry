namespace Foundry.Application.Access;

/// <summary>Refusal: a personal token has one of the three permissions, and the text names none of them (A6.1).</summary>
public sealed class TokenPermissionUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TokenPermissionUnreadable";
}
