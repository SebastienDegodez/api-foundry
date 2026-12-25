namespace Foundry.Application.TeamSpace;

/// <summary>Refusal: Foundry knows no team space of this identifier, so no repository is attached to it nor detached from it (A2.8), and no API assigned to it (A4.1).</summary>
public sealed class AttachedSpaceUnknownException(string space) : Exception(Reason)
{
    /// <summary>The reason code of the refusal, the one of a space nobody knows; the entry point picks the message.</summary>
    public const string Reason = "SpaceUnknown";

    public string Space { get; } = space;
}
