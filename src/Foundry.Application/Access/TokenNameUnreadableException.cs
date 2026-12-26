namespace Foundry.Application.Access;

/// <summary>Refusal: a personal token has a name with a letter or a digit, of 100 characters at most and none that nobody sees (A6.1).</summary>
public sealed class TokenNameUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "TokenNameUnreadable";
}
