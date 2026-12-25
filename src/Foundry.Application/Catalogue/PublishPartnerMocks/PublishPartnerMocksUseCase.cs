using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="PublishPartnerMocksCommand"/> (FR-604, FR-602): brings the sandbox repository an administrator declared to
/// the mocks last written for the partner companies (<see cref="PublishedMocks"/>), by git alone; Foundry never writes to
/// Microcks. The workflow of the repository comes first, in a pull request a person merges: nothing else is proposed before.
/// Then every change of the mocks goes through the one pull request open from their branch: opened, or rewritten when what it
/// changes is not what is wanted, or is no longer on top of the default branch; closed once nothing is to change; merged by
/// Foundry only when what it changes is exactly what is wanted now, and its check succeeded at the very commit read. Two
/// replicas that run at once propose the same from the same branch.
/// The journal, or the forge, that cannot be read ends the pass before anything is written, and the next one starts again.
/// </summary>
public sealed class PublishPartnerMocksUseCase(
    IPartnerMockPublicationSources sources, IKeptPartnerDecisionsGateway journal, ISandboxRepositoryForgeGateway forge, TimeProvider clock)
{
    /// <summary>How long the writes of one pull request may take, each of its files being sent apart; one cut short is written again by the next pass.</summary>
    private static readonly TimeSpan ForgeWrites = TimeSpan.FromMinutes(2);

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
        var change = read.Files.ChangeTo([.. wanted.Files.Select(file => file.File())], wanted.Held).First();
        using WriteBudget budget = WriteBudget.After(ForgeWrites, cancellationToken);
        switch (read.Mocks)
        {
            case null when change.IsEmpty:
                return;
            case { } proposed when change.IsEmpty:
                await forge.CloseAsync(repository, proposed, budget.Token);
                return;
            case { State: SandboxProposalState.Waiting } waiting when waiting.Change.IsThatOf(change):
                return;
            case { State: SandboxProposalState.Ready } ready when ready.Change.IsThatOf(change):
                await forge.MergeAsync(repository, ready, budget.Token);
                return;
            default:
                await forge.ProposeAsync(repository, PullRequestOf(change, wanted), budget.Token);
                return;
        }
    }

    private SandboxPullRequest PullRequestOf(SandboxChange change, PublishedMocks wanted)
    {
        var written = change.Written.Select(file => file.Path).ToHashSet(StringComparer.Ordinal);
        return new SandboxPullRequest(SandboxPullRequest.MocksBranch,
            sources.WordsOf(MocksOf(change.Written.Select(file => file.Path)), MocksOf(change.Removed)),
            [.. wanted.Files.Where(file => written.Contains(file.Path))], change.Removed);
    }

    /// <summary>The names of the mocks these files are of.</summary>
    private static IReadOnlyList<string> MocksOf(IEnumerable<string> paths) => [.. paths.Select(path => path.Split('/')[1]).Distinct()];
}
