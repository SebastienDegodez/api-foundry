namespace Foundry.Domain.Access;

/// <summary>Refusal: a team space is identified by lower-case letters, digits and hyphens, the first one a letter or a digit, 63 at most when it is created (A2.2).</summary>
public sealed class SpaceIdentifierUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SpaceIdentifierUnreadable";
}
