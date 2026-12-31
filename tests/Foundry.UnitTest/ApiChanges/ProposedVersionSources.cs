using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.ApiChanges;

/// <summary>
/// In-memory doubles of what the comparison of a proposed version reads and keeps (EP-003-S02): Microcks' imported APIs
/// with the repository of their importer, their import date and their contract text; the administrator's bindings; the
/// audit rules of the teams, none chosen, as the pass audits each contract it sees change (EP-001-S03); the forge of the
/// bound repositories, with its pull requests (open, merged on a date, or closed) and the contract file each
/// changes at its head; and the store of the catalogue. The texts are the reference contracts of
/// <c>tests/Resources/reference/api-changes/</c>. The use cases are tested on in-memory implementations of their
/// interfaces, the convention of Foundry.UnitTest (CONTRIBUTING.md, Domain changes; AGENTS.md, Test placement rules), as
/// <c>CatalogueSources</c> does; the mocking strategy of the repository stays Microcks (skraft-config.json): the real
/// Microcks and the GitHub simulation are read in containers by the walking skeleton (§11 Tests).
/// </summary>
internal sealed class ProposedVersionSources : IMicrocksContractsGateway, IInstanceBindings, ITeamAuditRulesGateway, IRepositoryPullRequestsGateway, ICatalogueStoreGateway, ITrafficDivergencesGateway
{
    public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(ContractOf(api));

    public ValueTask<IReadOnlyList<PullRequestContract>> ContractsOfAsync(RepositoryName repository, OpenPullRequest pullRequest, CancellationToken cancellationToken) =>
        FailingRead(pullRequest.Number) is { } failure ? throw failure : ValueTask.FromResult<IReadOnlyList<PullRequestContract>>(ContractsOf(repository, pullRequest));

    public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        stopped ? throw new MicrocksUnavailableException() : ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

    public ValueTask<IReadOnlyList<OpenPullRequest>> OpenOnAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<OpenPullRequest>>(OpenOn(repository));

    public ValueTask<PullRequestOutcome?> OutcomeOfAsync(RepositoryName repository, int number, CancellationToken cancellationToken) =>
        ValueTask.FromResult<PullRequestOutcome?>(OutcomeOf(repository, number));

    public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
        stopped ? throw new MicrocksUnavailableException() : ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

    private readonly List<ImportedApi> imported = [];
    private readonly Dictionary<ApiIdentity, string> contracts = [];
    private readonly List<TeamBinding> bindings = [];
    private readonly List<ForgePullRequest> pullRequests = [];
    private readonly HashSet<RepositoryName> unreachable = [];
    private readonly HashSet<RepositoryName> unreadableContracts = [];
    private readonly HashSet<RepositoryName> unreadableOutcomes = [];
    private InternalCatalogue? kept;
    private bool stopped;

    /// <summary>Why the comparison of this proposed text fails; none unless a test says so.</summary>
    public Func<string, Exception?> Failing { get; set; } = _ => null;

    /// <summary>Why the files of this pull request cannot be read, its forge answering; none unless a test says so.</summary>
    public Func<int, Exception?> FailingRead { get; set; } = _ => null;

    /// <summary>How many times the contract files of a pull request were read at its head.</summary>
    public int ContractReads { get; private set; }

    /// <summary>How many times the open pull requests of a repository were listed.</summary>
    public int PullRequestListings { get; private set; }

    /// <summary>How many times Microcks was asked for the text of a contract (the versions in force of the pass, and the audits).</summary>
    public int ContractTextReads { get; private set; }

    /// <summary>How many times the forge was asked what became of a pull request no longer listed open.</summary>
    public int OutcomeReads { get; private set; }

    /// <summary>How many times <c>diff.classifier v1</c> was asked to classify two contracts.</summary>
    public int Classifications { get; private set; }

    /// <summary>Counts one classification of two contracts.</summary>
    public void Classified() => Classifications++;

    public void Bind(TeamBinding binding) => bindings.Add(binding);

    public void Import(ImportedApi api, string contract)
    {
        imported.Add(api);
        contracts[api.Api] = contract;
    }

    /// <summary>Microcks holds this API without a contract it can give.</summary>
    public void ImportWithoutContract(ImportedApi api) => imported.Add(api);

    /// <summary>Microcks no longer holds this API.</summary>
    public void Delete(ApiIdentity api)
    {
        imported.RemoveAll(held => held.Api == api);
        contracts.Remove(api);
    }

    public void Open(RepositoryName repository, int number, string head, string path, string contract) =>
        pullRequests.Add(new ForgePullRequest(repository, number, head, [new PullRequestContract(path, contract)], new PullRequestOutcome(PullRequestState.Open, null)));

    /// <summary>The open pull request also changes this contract file, at the same head.</summary>
    public void AlsoChange(int number, string path, string contract)
    {
        var pullRequest = Numbered(number);
        pullRequests[pullRequests.IndexOf(pullRequest)] = pullRequest with { Files = [.. pullRequest.Files, new PullRequestContract(path, contract)] };
    }

    public void Push(int number, string head, string contract)
    {
        var pullRequest = Numbered(number);
        pullRequests[pullRequests.IndexOf(pullRequest)] = pullRequest with
        {
            Head = head,
            Files = [.. pullRequest.Files.Select(file => file with { Content = contract })],
        };
    }

    /// <summary>Microcks is stopped: it no longer lists the APIs it holds (EP-003-S10, AC-05).</summary>
    public void Stop() => stopped = true;

    /// <summary>The forge of this repository no longer answers.</summary>
    public void Unreachable(RepositoryName repository) => unreachable.Add(repository);

    /// <summary>The forge of this repository lists its open pull requests but no longer gives the contract files of one.</summary>
    public void ContractsUnreadable(RepositoryName repository) => unreadableContracts.Add(repository);

    /// <summary>The forge of this repository lists its open pull requests but no longer tells what became of one.</summary>
    public void OutcomesUnreadable(RepositoryName repository) => unreadableOutcomes.Add(repository);

    public void End(int number, PullRequestOutcome outcome)
    {
        var pullRequest = Numbered(number);
        pullRequests[pullRequests.IndexOf(pullRequest)] = pullRequest with { Outcome = outcome };
    }

    /// <summary>No pull request is open on this repository: the forge holds none.</summary>
    public void NoneOpenOn(RepositoryName repository) =>
        pullRequests.RemoveAll(pullRequest => pullRequest.Repository == repository && pullRequest.Outcome.State == PullRequestState.Open);

    /// <summary>The APIs imported, each with the protocol it was imported with.</summary>

    public IReadOnlyList<ImportedApi> ImportedApis() => [.. imported];

    public ContractDocument? ContractOf(ApiIdentity api)
    {
        ContractTextReads++;
        return contracts.TryGetValue(api, out var contract) ? new ContractDocument(api.Name.Value + ".yaml", contract) : null;
    }

    public ValueTask<RepositoryOwners> OwnersAsync(CancellationToken cancellationToken) => new(new RepositoryOwners(bindings));

    public ValueTask<AuditRuleChoices?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        ValueTask.FromResult<AuditRuleChoices?>(null);

    public IReadOnlyList<OpenPullRequest> OpenOn(RepositoryName repository)
    {
        PullRequestListings++;
        return unreachable.Contains(repository) ? throw new RepositoryUnavailableException(repository.Forge) : [.. pullRequests
            .Where(pullRequest => pullRequest.Repository == repository && pullRequest.Outcome.State == PullRequestState.Open)
            .Select(pullRequest => pullRequest.Listed())];
    }

    public IReadOnlyList<PullRequestContract> ContractsOf(RepositoryName repository, OpenPullRequest pullRequest)
    {
        ContractReads++;
        return unreadableContracts.Contains(repository) ? throw new RepositoryUnavailableException(repository.Forge) : [.. pullRequests
            .Where(open => open.Repository == repository && open.Number == pullRequest.Number && open.Head == pullRequest.Head)
            .SelectMany(open => open.Files)];
    }

    public PullRequestOutcome? OutcomeOf(RepositoryName repository, int number)
    {
        OutcomeReads++;
        return unreadableOutcomes.Contains(repository) ? throw new RepositoryUnavailableException(repository.Forge) : pullRequests.FirstOrDefault(pullRequest => pullRequest.Repository == repository && pullRequest.Number == number)?.Outcome;
    }

    public Task WriteAsync(InternalCatalogue catalogue, CancellationToken cancellationToken)
    {
        kept = catalogue;
        return Task.CompletedTask;
    }

    public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(kept);

    /// <summary>No traffic counted: these scenarios compare versions, not traffic.</summary>
    public ValueTask<IReadOnlyList<CountedApiDivergences>> CountedUntilAsync(DateTimeOffset pass, CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<CountedApiDivergences>>([]);

    private ForgePullRequest Numbered(int number) => pullRequests.Single(pullRequest => pullRequest.Number == number);

    /// <summary>A pull request of the forge: its repository, number and head, the contract files it changes, and its outcome.</summary>
    private sealed record ForgePullRequest(RepositoryName Repository, int Number, string Head, IReadOnlyList<PullRequestContract> Files, PullRequestOutcome Outcome)
    {
        public OpenPullRequest Listed() => new(Number, new Uri($"https://github.com/{Repository.Value}/pull/{Number}"), Head);
    }
}

/// <summary>The clock of the instance in the scenarios of the proposed versions: set to the moment of each pass.</summary>
internal sealed class PassTime : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 12, 9, 9, 50, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}

/// <summary>The classifier of the proposed versions, counted: it answers as the real one and tells the sources it was asked.</summary>
internal sealed class CountedCompatibility(IContractCompatibility classifier, ProposedVersionSources sources) : IContractCompatibility
{
    public ValueTask<CatalogueCompatibility> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken)
    {
        sources.Classified();
        if (sources.Failing(proposed) is { } failure)
        {
            throw failure;
        }

        return classifier.ClassifyAsync(current, proposed, cancellationToken);
    }
}
