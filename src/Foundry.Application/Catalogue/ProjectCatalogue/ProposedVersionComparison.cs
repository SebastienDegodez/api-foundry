using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The comparisons of one pass of the projection (FR-301, NFR-03): for each repository bound to the team of an API, the
/// pull requests open on it (<see cref="PullRequestContracts"/>); each contract file one of them changes, read at its
/// head, is a proposed version of the API it names (<see cref="IdentifyContractVersionUseCase"/>), the first by path
/// order, unless it has the shape and the version of the version in force; it is compared with the text Microcks holds
/// of the version in force (<see cref="RetrieveImportedContractUseCase"/>) by <c>diff.classifier v1</c>
/// (<see cref="ClassifyCompatibilityUseCase"/>), each change kept with its verdict, dated by the pass. The same prints,
/// proposed and in force, keep the comparison of the previous pass and its date: nothing is computed again. A repository
/// whose forge does not answer keeps the comparisons of the previous pass. A pull request no longer listed open withdraws
/// its comparison once closed without a merge, and keeps it merged once merged, until a more recent comparison of the same
/// API (<see cref="VersionComparisons.KeptOf"/>).
/// </summary>
internal sealed class ProposedVersionComparison(
    PullRequestContracts pullRequests,
    IdentifyContractVersionUseCase versions,
    RetrieveImportedContractUseCase imported,
    ClassifyCompatibilityUseCase compatibility,
    VersionComparisons previous,
    DateTimeOffset now)
{
    private readonly Dictionary<ApiIdentity, ContractInForce?> inForce = [];

    public VersionComparisons Compare(IReadOnlyList<BoundApi> apis) =>
        VersionComparisons.KeptOf(apis.SelectMany(api => api.Repositories).Distinct()
            .SelectMany(repository => On(repository, [.. apis.Where(api => api.Repositories.Contains(repository))])));

    private IReadOnlyList<VersionComparison> On(RepositoryName repository, IReadOnlyList<BoundApi> apis)
    {
        try
        {
            var open = pullRequests.OpenOn(repository);
            var listed = open.Select(pullRequest => new PullRequestKey(repository, pullRequest.Number)).ToHashSet();
            return [
                .. open.SelectMany(pullRequest => ProposedBy(repository, pullRequest, apis)),
                .. previous.On(repository).Where(comparison => !listed.Contains(comparison.PullRequest())).Select(Ended).OfType<VersionComparison>()];
        }
        catch (RepositoryUnavailableException)
        {
            return [.. previous.On(repository)];
        }
    }

    /// <summary>
    /// The comparisons of an open pull request: those of the previous pass as they are when its head did not move and the
    /// shape in force did not change, so that no file is read; otherwise the comparisons of the files read at its head.
    /// </summary>
    private IEnumerable<VersionComparison> ProposedBy(RepositoryName repository, OpenPullRequest open, IReadOnlyList<BoundApi> apis)
    {
        var pullRequest = new ProposingPullRequest(new PullRequestKey(repository, open.Number), new PullRequestHead(open.Address, open.Head));
        var compared = previous.ProposedBy(pullRequest.Key);
        if (compared.Any() && compared.All(comparison => comparison.IsAt(open.Head) && InForceOf(comparison, apis) is { } current && comparison.ComparedInForce(current.Print())))
        {
            return compared;
        }

        var proposals = Proposals(repository, open);
        return apis
            .Select(api => proposals.FirstOrDefault(proposal => proposal.Names(api.InForce.Name)) is { } proposal ? Compared(api, pullRequest, proposal, compared) : null)
            .OfType<VersionComparison>();
    }

    private ContractInForce? InForceOf(VersionComparison comparison, IReadOnlyList<BoundApi> apis) =>
        apis.FirstOrDefault(api => api.InForce.Name == comparison.Api()) is { } api ? InForce(api.InForce) : null;

    /// <summary>
    /// A comparison whose pull request is no longer listed open (Q2): withdrawn once it closed without a merge; kept, merged
    /// on the date the forge gives, once merged; kept as it is when the forge cannot tell, or once already merged.
    /// </summary>
    private VersionComparison? Ended(VersionComparison comparison)
    {
        if (comparison.IsMerged())
        {
            return comparison;
        }

        var outcome = pullRequests.OutcomeOf(comparison.PullRequest().Repository, comparison.PullRequest().Number);
        return outcome switch
        {
            { State: PullRequestState.Closed } => null,
            { State: PullRequestState.Merged, MergedAt: { } mergedAt } => comparison.MergedOn(mergedAt),
            _ => comparison,
        };
    }

    /// <summary>The contract files the pull request changes, read at its head, by path order, that are an OpenAPI 3.x document within the bounds.</summary>
    private List<ProposedContract> Proposals(RepositoryName repository, OpenPullRequest open) =>
        [.. pullRequests.ContractsOf(repository, open)
            .OrderBy(file => file.Path, StringComparer.Ordinal)
            .Select(file => versions.Identify(file.Content) is { } identified ? new ProposedContract(file.Content, identified) : null)
            .OfType<ProposedContract>()];

    /// <summary>
    /// The comparison of a proposed version: none when it has the shape and the version of the version in force; the one of
    /// the previous pass, with its date, read at the new head, when the prints are the same (NFR-03); a new one otherwise.
    /// </summary>
    private VersionComparison? Compared(BoundApi api, ProposingPullRequest pullRequest, ProposedContract proposal, VersionComparisons compared)
    {
        if (InForce(api.InForce) is not { } current)
        {
            return null;
        }

        var print = new ComparisonPrint(current.Print(), proposal.Identified.Print);
        if (print.ProposesNothing())
        {
            return null;
        }

        return compared.Of(api.InForce.Name).FirstOrDefault(comparison => comparison.Compared(print))?.MovedTo(pullRequest.Head) ?? new VersionComparison(
            new ComparisonSubject(api.InForce.Name, pullRequest),
            new ComparisonOutcome(
                new ComparisonBasis(new ComparedVersions(api.InForce.Version, new ApiVersion(proposal.Identified.Version)), print),
                new ComparisonFindings(ComparisonState.ProposedAt(now), Changes(current, proposal))));
    }

    /// <summary>The changes <c>diff.classifier v1</c> gives, grouped by operation, each operation named by its <c>operationId</c> in the proposed contract, else in the contract in force.</summary>
    private ChangedOperations Changes(ContractInForce current, ProposedContract proposal)
    {
        var classified = compatibility.Classify(current.Text, proposal.Text);
        if (classified.Compatibility == ContractCompatibilityViewModel.Unavailable)
        {
            return ChangedOperations.None;
        }

        IReadOnlyList<IdentifiedOperation> named = [.. proposal.Identified.Operations, .. current.Identified?.Operations ?? []];
        return ChangedOperations.Of(classified.Changes.GroupBy(change => change.Operation).Select(operation => new ChangedOperation(
            new OperationName(new OperationKey(operation.Key), named.FirstOrDefault(identified => identified.Key == operation.Key && identified.Id is not null)?.Id),
            new OperationChanges(operation.Select(change => new OperationChange(
                new ChangeSite(new ChangePlace(change.Part, [.. change.Location]), new ChangeFacet(change.Kind, change.Value)),
                new ChangeJudgement(change.Sign, change.Verdict)))))));
    }

    /// <summary>The text Microcks holds of the version in force, read once a pass; none when Microcks holds no OpenAPI contract of it.</summary>
    private ContractInForce? InForce(ApiIdentity api)
    {
        if (!inForce.TryGetValue(api, out var known))
        {
            known = Retrieved(api);
            inForce[api] = known;
        }

        return known;
    }

    private ContractInForce? Retrieved(ApiIdentity api)
    {
        try
        {
            var text = imported.Retrieve(api).Content;
            return new ContractInForce(text, versions.Identify(text));
        }
        catch (Exception unavailable) when (unavailable is ImportedApiNotFoundException or ContractNotSupportedException)
        {
            return null;
        }
    }

    /// <summary>A contract file a pull request changes, and what it is.</summary>
    private sealed record ProposedContract(string Text, ContractVersionPrint Identified)
    {
        public bool Names(ApiName api) => Identified.Name == api.Value;
    }

    /// <summary>The text of the version in force, and what it is; none when it cannot be read.</summary>
    private sealed record ContractInForce(string Text, ContractVersionPrint? Identified)
    {
        public string Print() => Identified?.Print ?? string.Empty;
    }
}
