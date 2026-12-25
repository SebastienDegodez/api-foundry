using System.Text.Json.Nodes;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.PartnerMocks;

/// <summary>
/// The sandbox repository and the Microcks behind it, in memory: the forge as Foundry reads and writes it, and what its CI does
/// each minute (<see cref="Minute"/>), as the workflow Foundry gives it: the check of the pull request open, then the import of
/// the default branch into Microcks, one version of each mock, and the removal of those that are no longer there. The real
/// workflow and the real Microcks are run by <c>PartnerMocksInMicrocksTest</c>, the real GitHub adapter by its own tests.
/// </summary>
internal sealed class SandboxDouble : ISandboxRepositoryForgeGateway
{
    private readonly SortedDictionary<string, string> main = new(StringComparer.Ordinal);
    private readonly Dictionary<PartnerMockName, ServedPartnerMock> served = [];
    private readonly Lock gate = new();
    private readonly SortedDictionary<string, PullRequest> mocks = new(StringComparer.Ordinal);
    private PullRequest? workflow;
    private int commits;

    internal bool Unavailable { get; set; }

    internal bool ChecksFail { get; set; }

    /// <summary>How many of the next pull requests the check does not succeed on, whatever they hold: a run cancelled, a runner lost.</summary>
    internal int FailingChecks { get; set; }

    /// <summary>The mocks the check of the workflow refuses, wherever they are written.</summary>
    internal HashSet<string> RefusedMocks { get; } = [];

    /// <summary>How the pull requests whose check succeeded stand: ready, or held by the rules of the repository.</summary>
    internal SandboxProposalState OnceChecked { get; set; } = SandboxProposalState.Ready;

    /// <summary>Whether the forge refuses each merge it is asked for.</summary>
    internal bool RefusesMerges { get; set; }

    internal List<string> MissingRights { get; } = [];

    /// <summary>What Foundry merged, in order, by path then text.</summary>
    internal List<IReadOnlyDictionary<string, string>> Merged { get; } = [];

    internal IReadOnlyDictionary<string, string> Main => main;

    internal int Opened { get; private set; }

    /// <summary>How many times a pull request was opened or written again.</summary>
    internal int Proposals => commits;

    internal bool MicrocksUnavailable { get; set; }

    internal IReadOnlyList<ServedPartnerMock>? Served => MicrocksUnavailable ? null : [.. served.Values];

    /// <summary>The branches of the pull requests open now.</summary>
    internal IReadOnlyList<string> Open => [.. mocks.Values.Prepend(workflow).OfType<PullRequest>().Select(open => open.Asked.Branch.Value)];

    internal void Hold(string path) => main[path] = "print()";

    public Task RequireRightsAsync(RepositoryName repository, CancellationToken cancellationToken)
    {
        Answer(repository);
        return MissingRights.Count > 0 ? throw new SandboxRightMissingException(MissingRights) : Task.CompletedTask;
    }

    public Task<SandboxReading> ReadAsync(RepositoryName repository, BranchName workflow, CancellationToken cancellationToken)
    {
        Answer(repository);
        lock (gate)
        {
            return Task.FromResult(new SandboxReading(
                SandboxTree.Of(main.Select(file => new SandboxFile(file.Key, BlobId.Of(file.Value)))),
                [.. mocks.Values.Select(open => new SandboxProposal(open.Asked.Branch, open.Number, open.Head, new Uri("https://github.com/acme-org/sandbox/pull/" + open.Number), ChangeOf(open), open.State) { CheckedAt = open.CheckedAt })],
                this.workflow?.Asked.Branch == workflow ? new Uri("https://github.com/acme-org/sandbox/pull/2") : null));
        }
    }

    public async Task ProposeAsync(RepositoryName repository, SandboxPullRequest pullRequest, CancellationToken cancellationToken)
    {
        Answer(repository);
        await Task.Yield();
        lock (gate)
        {
            commits++;
            var former = SandboxPullRequest.IsOfMocks(pullRequest.Branch) ? mocks.GetValueOrDefault(pullRequest.Branch.Value) : workflow;
            Opened += former is null ? 1 : 0;
            var proposed = new PullRequest(pullRequest, "commit-" + commits, SandboxProposalState.Waiting) { Number = former?.Number ?? Opened };
            if (SandboxPullRequest.IsOfMocks(pullRequest.Branch))
            {
                mocks[pullRequest.Branch.Value] = proposed;
            }
            else
            {
                workflow = proposed;
            }
        }
    }

    public Task MergeAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken)
    {
        Answer(repository);
        lock (gate)
        {
            if (!RefusesMerges && mocks.GetValueOrDefault(proposal.Branch.Value) is { State: SandboxProposalState.Ready } ready && ready.Head == proposal.Head)
            {
                Merge(ready.Asked);
                mocks.Remove(proposal.Branch.Value);
            }

            return Task.CompletedTask;
        }
    }

    public Task CloseAsync(RepositoryName repository, SandboxProposal proposal, CancellationToken cancellationToken)
    {
        Answer(repository);
        mocks.Remove(proposal.Branch.Value);
        return Task.CompletedTask;
    }

    /// <summary>Thomas reviews the pull request of the workflow, and merges it.</summary>
    internal void MergeWorkflow()
    {
        foreach (var file in workflow!.Asked.Written)
        {
            main[file.Path] = file.Text;
        }

        workflow = null;
    }

    /// <summary>Another person pushes this file on the branch of the pull request of the mocks.</summary>
    internal void Push(string path, string text)
    {
        var asked = mocks[SandboxPullRequest.MocksBranch.Value].Asked;
        mocks[asked.Branch.Value] = new PullRequest(asked with { Written = [.. asked.Written.Where(file => file.Path != path), new SandboxText(path, text)] }, "commit-of-another", SandboxProposalState.Outdated);
    }

    /// <summary>A minute of its CI: what is on the default branch is imported, then each pull request open is checked.</summary>
    internal void Minute(DateTimeOffset now)
    {
        if (main.ContainsKey(SandboxWorkflow.Path) && !MicrocksUnavailable)
        {
            Import(now);
        }

        foreach (var waiting in mocks.Values.Where(open => open.State == SandboxProposalState.Waiting).ToList())
        {
            var refused = ChecksFail || FailingChecks-- > 0 || waiting.Asked.Written.Any(file => RefusedMocks.Contains(SandboxTree.MockOf(file.Path)));
            mocks[waiting.Asked.Branch.Value] = waiting with { State = refused ? SandboxProposalState.Refused : OnceChecked, CheckedAt = now };
        }
    }

    private void Import(DateTimeOffset now)
    {
        var folders = main.Keys.Where(path => path.StartsWith(SandboxTree.Mocks, StringComparison.Ordinal)).Select(path => path.Split('/')[1]).ToHashSet();
        foreach (var gone in served.Keys.Where(name => !folders.Contains(name.Value)).ToList())
        {
            served.Remove(gone);
        }

        foreach (var folder in folders)
        {
            var contract = main[$"mocks/{folder}/openapi.json"];
            var examples = JsonNode.Parse(main[$"mocks/{folder}/examples.yaml"].Split("\noperations: ")[1])!.AsObject().Sum(operation => operation.Value!.AsObject().Count);
            var name = PartnerMockName.Of(new ApiName(folder.Split("--")[0]), new PartnerCompanyId(folder.Split("--")[1]));
            var version = new ApiVersion(JsonNode.Parse(contract)!["info"]!["version"]!.GetValue<string>());
            if (!served.TryGetValue(name, out var former) || (former.Contract, former.Examples) != (PartnerMockPrint.Of(contract), examples))
            {
                served[name] = new ServedPartnerMock(name, version, PartnerMockPrint.Of(contract), examples, now);
            }
        }
    }

    private void Merge(SandboxPullRequest merged)
    {
        Merged.Add(merged.Written.ToDictionary(file => file.Path, file => file.Text));
        foreach (var file in merged.Written)
        {
            main[file.Path] = file.Text;
        }

        foreach (var path in merged.Removed)
        {
            main.Remove(path);
        }
    }

    private static SandboxChange ChangeOf(PullRequest open) =>
        new(open.Asked.Written.Select(file => file.File()).ToValueList(), open.Asked.Removed.ToValueList());

    private void Answer(RepositoryName repository)
    {
        if (repository.Forge != Forge.GitHub)
        {
            throw new SandboxForgeNotServedException(repository.Forge);
        }

        if (Unavailable)
        {
            throw new SandboxForgeUnavailableException(repository.Forge);
        }
    }

    private sealed record PullRequest(SandboxPullRequest Asked, string Head, SandboxProposalState State)
    {
        internal int Number { get; init; }

        internal DateTimeOffset? CheckedAt { get; init; }
    }
}
