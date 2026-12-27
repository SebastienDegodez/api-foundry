using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>Refusal: the team space to archive is archived already (A2.2).</summary>
public sealed class SpaceAlreadyArchivedException(TeamSpaceId space) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SpaceAlreadyArchived";

    public TeamSpaceId Space { get; } = space;
}
