using Foundry.Domain.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// The automatic merges of the instance (E4.3): the one of a proposal of a team space, and every one still awaiting the
/// forge. Kept as the proposals are.
/// </summary>
public interface IAutomaticMergesGateway : IKeptAutomaticMergesGateway
{
    /// <summary>Keeps that automatic merge.</summary>
    ValueTask SaveAsync(AutomaticMerge merge, CancellationToken cancellationToken);
}
