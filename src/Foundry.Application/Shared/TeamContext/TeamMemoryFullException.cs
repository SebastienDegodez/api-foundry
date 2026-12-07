using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Refusal: the team space's discards hold as many bytes as its memory keeps, so one more discard is refused rather than
/// another one forgotten (E4.2, §11 Audit); names the team space. An administrator makes room in its journal.
/// </summary>
public sealed class TeamMemoryFullException(TeamSpaceId teamSpaceId) : Exception(Reason)
{
    /// <summary>The reason code of the refusal.</summary>
    public const string Reason = "TeamMemoryFull";

    /// <summary>The team space whose discards are full.</summary>
    public TeamSpaceId TeamSpaceId { get; } = teamSpaceId;
}
