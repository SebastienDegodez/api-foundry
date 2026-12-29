namespace Foundry.Application.Access;

/// <summary>Refusal of the administration of a team space given to a token by someone who does not administer that space (A6.1).</summary>
public sealed class SpaceAdministrationMissingException(string teamSpace) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SpaceAdministrationMissing";

    public string TeamSpace { get; } = teamSpace;
}
