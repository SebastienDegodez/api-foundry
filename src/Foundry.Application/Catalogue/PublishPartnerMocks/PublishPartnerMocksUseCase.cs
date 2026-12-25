using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="PublishPartnerMocksCommand"/> (FR-604, FR-602): brings the sandbox repository an administrator declared to
/// the mocks last written for the partner companies (<see cref="PublishedMocks"/>), by git alone; Foundry never writes to
/// Microcks. The workflow of the repository comes first, in a pull request a person merges: nothing else is proposed before.
/// Then the removals go through a pull request of their own, first, and the mocks to write through another, together. When its
/// check refuses that one, each of its mocks gets its own: those that are right are merged, and the one that is not stays open
/// without delaying a closing nor a mask of the others. What a refused mock served before stays, unless a decision is newer than
/// it (<see cref="PublishedMocks.Outdate"/>): it may then hold what was masked since, and is removed, whether the mock has a pull
/// request of its own or none is left for it. The same change is proposed again a while after a check that did not succeed
/// (<see cref="SandboxChange.RetryDelay"/>), so that no decision ever waits for a person because of a red check.
/// Each is opened, or rewritten when what it changes is not what is wanted, or is no longer on top of the default
/// branch; closed once nothing is to change; merged by Foundry only when what it changes is exactly what is wanted now, whoever opened it, and its check succeeded at the very commit read. Two replicas that run at
/// once propose the same from the same branches.
/// The journal, or the forge, that cannot be read ends the pass before anything is written, and the next one starts again.
/// </summary>
public sealed class PublishPartnerMocksUseCase(
    IPartnerMockPublicationSources sources, IKeptPartnerDecisionsGateway journal, ISandboxRepositoryForgeGateway forge, TimeProvider clock)
{
    /// <summary>How long the writes of one pull request may take, each of its files being sent apart; one cut short is written again by the next pass.</summary>
    private static readonly TimeSpan ForgeWrites = TimeSpan.FromMinutes(2);

    /// <summary>The most mocks refused that wait each in its own pull request: past it, something else than a mock is wrong.</summary>
    private const int MostAlone = 10;

    public async Task HandleAsync(PublishPartnerMocksCommand command, CancellationToken cancellationToken)
    {
        if (await sources.CurrentAsync(cancellationToken) is not { Name: var repository })
        {
            return;
        }

        var workflow = sources.Workflow();
        var read = await forge.ReadAsync(repository, workflow.Branch(), cancellationToken);
        if (!read.Files.Holds(workflow.Files.Select(file => file.File())) && read.WorkflowPullRequest is null)
        {
            using WriteBudget budget = WriteBudget.After(ForgeWrites, cancellationToken);
            await forge.ProposeAsync(repository, new SandboxPullRequest(workflow.Branch(), sources.WordsOfWorkflow(), workflow.Files, []), budget.Token);
        }

        if (read.HasWorkflow)
        {
            await PublishAsync(repository, read, await WantedAsync(cancellationToken), cancellationToken);
        }
    }

    private async Task<PublishedMocks> WantedAsync(CancellationToken cancellationToken)
    {
        var privates = await sources.PrivateApisAsync(cancellationToken);
        var decisions = await journal.ReadAsync(cancellationToken);
        var masks = await journal.ReadMasksAsync(cancellationToken);
        var wanted = PublishedMocks.None;
        foreach (var company in await sources.ReadAsync(cancellationToken))
        {
            var id = company.Declared.Id;
            var open = decisions.OpenTo(id).Where(api => !privates.Hold(api))
                .Select(api => new OpenedMock(new PartnerOpening(api, id), PartnerMockDecisions.LastAbout(new PartnerOpening(api, id), decisions, masks)));
            wanted = wanted.And([.. open], await sources.MocksOfAsync(id, cancellationToken), clock.GetUtcNow());
        }

        return wanted;
    }

    private async Task PublishAsync(RepositoryName repository, SandboxReading read, PublishedMocks wanted, CancellationToken cancellationToken)
    {
        var change = read.Files.ChangeTo([.. wanted.Files.Select(file => file.File())], wanted.Held);
        var alone = read.Mocks.Select(proposal => SandboxPullRequest.MockOf(proposal.Branch)).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var together = change.WritesBut(alone);
        var isRefused = !together.IsEmpty && read.From(SandboxPullRequest.MocksBranch) is { State: SandboxProposalState.Refused } refused && refused.Change.IsThatOf(together);
        var apart = isRefused ? together.Mocks().Take(MostAlone - alone.Count).ToList() : [];
        // Refused together, and no pull request left for any of them alone: none of those that remain goes through for now.
        var stuck = isRefused && apart.Count == 0 ? change.Mocks().Where(mock => !alone.Contains(mock)) : [];
        var outdated = RefusedAlone(read, change).Concat(stuck).Where(mock => wanted.Outdate(read.Files, mock)).ToHashSet(StringComparer.Ordinal);
        using WriteBudget budget = WriteBudget.After(ForgeWrites, cancellationToken);
        var sandbox = new Sandbox(repository, read, wanted, budget.Token);
        await BringAsync(sandbox, SandboxPullRequest.RemovalsBranch, read.Files.Without(change, outdated).Removals());
        foreach (var mock in alone)
        {
            await BringAsync(sandbox, SandboxPullRequest.BranchOf(mock), change.WritesOf(mock));
        }

        if (apart.Count == 0)
        {
            await BringAsync(sandbox, SandboxPullRequest.MocksBranch, together);
        }

        foreach (var mock in apart)
        {
            await ProposeAsync(sandbox, SandboxPullRequest.BranchOf(mock), change.WritesOf(mock));
        }
    }

    /// <summary>The mocks the check refused, each alone, as they are wanted now.</summary>
    private static IEnumerable<string> RefusedAlone(SandboxReading read, SandboxChange change) =>
        read.Mocks.Where(proposal => proposal.State == SandboxProposalState.Refused && SandboxPullRequest.MockOf(proposal.Branch) is { } mock && proposal.Change.IsThatOf(change.WritesOf(mock)))
            .Select(proposal => SandboxPullRequest.MockOf(proposal.Branch)!);

    /// <summary>Brings the pull request of this branch to this change: closed when there is none, merged once it is ready with it, proposed again a while after a check that did not succeed.</summary>
    private async Task BringAsync(Sandbox sandbox, BranchName branch, SandboxChange change)
    {
        switch (sandbox.Read.From(branch))
        {
            case null when change.IsEmpty:
                return;
            case { } proposed when change.IsEmpty:
                await forge.CloseAsync(sandbox.Repository, proposed, sandbox.Token);
                return;
            case { State: SandboxProposalState.Ready } ready when ready.Change.IsThatOf(change):
                await forge.MergeAsync(sandbox.Repository, ready, sandbox.Token);
                return;
            case { State: not SandboxProposalState.Outdated } waiting when waiting.Change.IsThatOf(change) && !waiting.IsToRetry(clock.GetUtcNow()):
                return;
            default:
                await ProposeAsync(sandbox, branch, change);
                return;
        }
    }

    private async Task ProposeAsync(Sandbox sandbox, BranchName branch, SandboxChange change)
    {
        var written = change.Written.Select(file => file.Path).ToHashSet(StringComparer.Ordinal);
        await forge.ProposeAsync(sandbox.Repository, new SandboxPullRequest(branch,
            sources.WordsOf(change.Mocks(), [.. change.Removed.Select(SandboxTree.MockOf).Distinct()]),
            [.. sandbox.Wanted.Files.Where(file => written.Contains(file.Path))], change.Removed), sandbox.Token);
    }

    /// <summary>The repository as it was read, what it must hold, and the token of the writes of the pass.</summary>
    private sealed record Sandbox(RepositoryName Repository, SandboxReading Read, PublishedMocks Wanted, CancellationToken Token);
}
