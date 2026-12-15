using Foundry.Application.Shared;

namespace Foundry.Application.Proposal;

/// <summary>
/// Port: where the retention says which team space it could not forget the proposals of and leaves them to the next round.
/// The failure is already <see cref="Printable"/>.
/// </summary>
public interface IProposalRetentionLog
{
    void NotForgotten(string teamSpaceId, string failure);
}
