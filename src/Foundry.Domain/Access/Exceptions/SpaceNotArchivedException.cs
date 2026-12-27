using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>Refusal: the team space to restore is not archived (A2.2).</summary>
public sealed class SpaceNotArchivedException(TeamSpaceId space) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SpaceNotArchived";

    public TeamSpaceId Space { get; } = space;
}
