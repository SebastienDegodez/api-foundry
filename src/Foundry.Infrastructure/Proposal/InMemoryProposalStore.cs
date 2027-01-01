using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The proposals of every team space, kept in memory behind one lock: a proposal is found only in its own team space
/// (P-I4), saving replaces the proposal of the same identity, and a reader never sees the list being changed. It keeps the
/// proposal objects themselves: it is NOT safe for two requests that mutate the same proposal at once. It suits the command
/// line and one request at a time; a server needs a lock per proposal or copies, and persistence. It is also the unit of
/// work of a command: with no transaction to open, committing a changed proposal is saving it. It stamps the
/// first save of each proposal with its clock, from which its retention counts (<see cref="IKeptProposalsGateway"/>).
/// </summary>
internal sealed class InMemoryProposalStore(TimeProvider? time = null) : IProposalRepository, IUnitOfWork, IKeptProposalsGateway
{
    private readonly Lock gate = new();
    private readonly TimeProvider clock = time ?? TimeProvider.System;
    private readonly List<Kept> kept = [];

    public ValueTask<Domain.Proposal.Proposal?> FindAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            return ValueTask.FromResult(kept.Select(entry => entry.Proposal).FirstOrDefault(proposal => proposal.IsIdentifiedBy(id, teamSpaceId)));
        }
    }

    public ValueTask SaveAsync(Domain.Proposal.Proposal proposal, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            var former = kept.Find(entry => entry.Proposal.SharesIdentityWith(proposal));
            kept.RemoveAll(entry => entry.Proposal.SharesIdentityWith(proposal));
            kept.Add(new Kept(proposal, TeamSpaceOf(proposal), former?.SubmittedAt ?? clock.GetUtcNow()));
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask RemoveAsync(ProposalId id, TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            kept.RemoveAll(entry => entry.Proposal.IsIdentifiedBy(id, teamSpaceId));
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask<IReadOnlyList<Domain.Proposal.Proposal>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            return ValueTask.FromResult<IReadOnlyList<Domain.Proposal.Proposal>>(
                [.. kept.Select(entry => entry.Proposal).Where(proposal => proposal.BelongsTo(teamSpaceId))]);
        }
    }

    public ValueTask CommitAsync(Domain.Proposal.Proposal proposal, CancellationToken cancellationToken) => SaveAsync(proposal, cancellationToken);

    public ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            return ValueTask.FromResult<IReadOnlyList<TeamSpaceId>>(
                [.. kept.Select(entry => entry.TeamSpace).Distinct().OrderBy(team => team.Value, StringComparer.Ordinal)]);
        }
    }

    /// <summary>Forgets the proposals of the team space first saved strictly before that time; one saved exactly then is kept.</summary>
    public ValueTask ForgetSubmittedBeforeAsync(TeamSpaceId teamSpaceId, DateTimeOffset oldestKept, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (gate)
        {
            kept.RemoveAll(entry => entry.TeamSpace == teamSpaceId && entry.SubmittedAt < oldestKept);
        }

        return ValueTask.CompletedTask;
    }

    private static TeamSpaceId TeamSpaceOf(Domain.Proposal.Proposal proposal) =>
        new(StoredProposal.Of(proposal, DateTimeOffset.UnixEpoch).TeamSpace);

    private sealed record Kept(Domain.Proposal.Proposal Proposal, TeamSpaceId TeamSpace, DateTimeOffset SubmittedAt);
}
