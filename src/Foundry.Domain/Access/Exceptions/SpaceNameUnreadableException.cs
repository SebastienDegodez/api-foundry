namespace Foundry.Domain.Access;

/// <summary>Refusal: a team space is shown under a name with a letter or a digit, of 100 characters at most and none that nobody sees (A2.2).</summary>
public sealed class SpaceNameUnreadableException() : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SpaceNameUnreadable";
}
