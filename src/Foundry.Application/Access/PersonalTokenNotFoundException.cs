namespace Foundry.Application.Access;

/// <summary>
/// Refusal: no personal token the caller may revoke has this identifier (A6.4). The answer is the same for a token nobody created and for one
/// of another person or of another team space, so that none is told to exist.
/// </summary>
public sealed class PersonalTokenNotFoundException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "PersonalTokenNotFound";
}
