using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>Refusal: Foundry knows no team space of this identifier to rename (A2.2).</summary>
public sealed class SpaceUnknownException(TeamSpaceId space) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "SpaceUnknown";

    public TeamSpaceId Space { get; } = space;
}
