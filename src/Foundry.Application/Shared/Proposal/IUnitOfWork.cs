namespace Foundry.Application.Shared.Proposal;

/// <summary>Persists the one proposal a command changed, in one transaction (CONTRIBUTING.md § Where code belongs, row « Command and handler »).</summary>
public interface IUnitOfWork
{

    /// <summary>Persists the proposal, in one transaction.</summary>
    ValueTask CommitAsync(Foundry.Domain.Proposal.Proposal proposal, CancellationToken cancellationToken);
}
