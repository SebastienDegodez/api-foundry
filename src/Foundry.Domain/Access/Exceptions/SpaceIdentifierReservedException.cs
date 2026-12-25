using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>Refusal: this identifier is the name of the group of the administrators of the instance, which never opens a team space (A2.2).</summary>
public sealed class SpaceIdentifierReservedException(TeamSpaceId space) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SpaceIdentifierReserved";

    public TeamSpaceId Space { get; } = space;
}
