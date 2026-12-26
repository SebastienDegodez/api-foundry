using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>Refusal: a person asks to join a team space where they have no role yet (A2.10).</summary>
public sealed class AlreadyInTeamSpaceException(TeamSpaceId space) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "AlreadyInTeamSpace";

    public TeamSpaceId Space { get; } = space;
}
