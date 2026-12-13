using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The comparison of the proposed versions at each pass of the projection (FR-301, NFR-03): for each repository bound to
/// the team of an API, the pull requests open on it (<see cref="PullRequestContracts"/>); each contract file one of them
/// changes, read at its head, is a proposed version of the API it names (<see cref="IContractVersions"/>), the first by
/// path order; it is compared with the text Microcks holds of the version in force, read once a pass
/// (<see cref="IImportedContracts"/>), by <c>diff.classifier v1</c> (<see cref="IContractCompatibility"/>), each change
/// kept with its verdict, dated by the pass. What is kept, compared again, withdrawn or merged is the rule of
/// <see cref="VersionComparisons"/>: <see cref="VersionComparisons.UnchangedFor"/>, <see cref="VersionComparisons.KeptOrComparedAgain"/>,
/// <see cref="VersionComparisons.NoLongerOpenOn"/>, <see cref="VersionComparisons.KeptWhileUnreachable"/> and
/// <see cref="VersionComparisons.KeptOf"/>.
/// </summary>
public sealed class ProposedVersionComparer(
    PullRequestContracts pullRequests,
    IContractVersions versions,
    IImportedContracts imported,
    IContractCompatibility compatibility)
{
    /// <summary>The comparisons of this pass, dated <paramref name="now"/>, starting from those <paramref name="previous"/> kept.</summary>
    public VersionComparisons Compare(IReadOnlyList<BoundApi> apis, VersionComparisons previous, DateTimeOffset now) =>
        new Pass(pullRequests, versions, imported, compatibility, previous, now).Compare(apis);

    /// <summary>One pass of the comparisons, which reads the text of each version in force once.</summary>
    private sealed class Pass(
        PullRequestContracts pullRequests,
        IContractVersions versions,
        IImportedContracts imported,
        IContractCompatibility compatibility,
        VersionComparisons previous,
        DateTimeOffset now)
    {
        private readonly Dictionary<ApiIdentity, ContractInForce?> inForce = [];

        public VersionComparisons Compare(IReadOnlyList<BoundApi> apis) =>
            VersionComparisons.KeptOf(apis.SelectMany(api => api.Repositories).Distinct()
                .SelectMany(repository => ComparisonsOn(repository, [.. apis.Where(api => api.Repositories.Contains(repository))])));

        private IReadOnlyList<VersionComparison> ComparisonsOn(RepositoryName repository, IReadOnlyList<BoundApi> apis)
        {
            try
            {
                var open = pullRequests.OpenOn(repository);
                return [
                    .. open.SelectMany(pullRequest => ProposedBy(repository, pullRequest, apis)),
                    .. previous.NoLongerOpenOn(repository, [.. open.Select(pullRequest => new PullRequestKey(repository, new PullRequestNumber(pullRequest.Number)))], EndOf)];
            }
            catch (RepositoryUnavailableException)
            {
                return [.. previous.KeptWhileUnreachable(repository)];
            }
        }

        /// <summary>
        /// The comparisons of an open pull request: those of the previous pass as they are while nothing they compared moved,
        /// so that no file is read; otherwise the comparisons of the files read at its head.
        /// </summary>
        private IEnumerable<VersionComparison> ProposedBy(RepositoryName repository, OpenPullRequest open, IReadOnlyList<BoundApi> apis)
        {
            var key = new PullRequestKey(repository, new PullRequestNumber(open.Number));
            var head = new PullRequestHead(open.Address, new CommitId(open.Head));
            if (previous.UnchangedFor(key, head.Commit, api => PrintInForce(api, apis)) is { } unchanged)
            {
                return unchanged;
            }

            var proposals = Proposals(repository, open);
            var pullRequest = new ProposingPullRequest(key, head);
            var previousOfPullRequest = previous.ProposedBy(key);
            return apis
                .Select(api => proposals.FirstOrDefault(proposal => proposal.Names(api.InForce.Name)) is { } proposal ? ComparisonOf(api, pullRequest, proposal, previousOfPullRequest) : null)
                .OfType<VersionComparison>();
        }

        /// <summary>The print of the shape in force of this API; none when it is not bound here or Microcks holds no contract of it.</summary>
        private OperationsPrint? PrintInForce(ApiName name, IReadOnlyList<BoundApi> apis) =>
            apis.FirstOrDefault(api => api.InForce.Name == name) is { } api ? InForce(api.InForce)?.Print() : null;

        /// <summary>What became of a pull request no longer listed open, as its forge tells it.</summary>
        private PullRequestEnd EndOf(PullRequestKey pullRequest)
        {
            var (repository, number) = pullRequest;
            return pullRequests.OutcomeOf(repository, number.Value) switch
            {
                { State: PullRequestState.Closed } => PullRequestEnd.Closed,
                { State: PullRequestState.Merged, MergedAt: { } mergedAt } => PullRequestEnd.MergedOn(mergedAt),
                _ => PullRequestEnd.Unknown,
            };
        }

        /// <summary>The contract files the pull request changes, read at its head, by path order, that are an OpenAPI 3.x document within the bounds.</summary>
        private List<ProposedContract> Proposals(RepositoryName repository, OpenPullRequest open) =>
            [.. pullRequests.ContractsOf(repository, open)
                .OrderBy(file => file.Path, StringComparer.Ordinal)
                .Select(file => versions.Identify(file.Content) is { } identified ? new ProposedContract(file.Content, identified) : null)
                .OfType<ProposedContract>()];

        /// <summary>The comparison of a proposed version, as <see cref="VersionComparisons.KeptOrComparedAgain"/> decides it among those of the previous pass.</summary>
        private VersionComparison? ComparisonOf(BoundApi api, ProposingPullRequest pullRequest, ProposedContract proposal, VersionComparisons previousOfPullRequest)
        {
            if (InForce(api.InForce) is not { } current)
            {
                return null;
            }

            var print = new ComparisonPrint(current.Print(), new OperationsPrint(proposal.Identified.Print));
            return previousOfPullRequest.KeptOrComparedAgain(api.InForce.Name, print, pullRequest.Head, () => new VersionComparison(
                new ComparisonSubject(api.InForce.Name, pullRequest),
                new ComparisonOutcome(
                    new ComparisonBasis(new ComparedVersions(api.InForce.Version, new ApiVersion(proposal.Identified.Version)), print),
                    new ComparisonFindings(ComparisonState.ProposedAt(now), Changes(current, proposal)))));
        }

        /// <summary>The changes <c>diff.classifier v1</c> gives, grouped by operation, each operation named by its <c>operationId</c> in the proposed contract, else in the contract in force.</summary>
        private ChangedOperations Changes(ContractInForce current, ProposedContract proposal)
        {
            var classified = compatibility.Classify(current.Text, proposal.Text);
            IReadOnlyList<IdentifiedOperation> named = [.. proposal.Identified.Operations, .. current.Identified?.Operations ?? []];
            return ChangedOperations.ClassifiedBy(new Classification(classified.Compatibility), () => classified.Changes.GroupBy(change => change.Operation).Select(operation => new ChangedOperation(
                new OperationName(new OperationKey(operation.Key), IdOf(operation.Key, named)),
                new OperationChanges(operation.Select(change => new OperationChange(
                    new ChangeSite(new ChangePlace(new MessagePart(change.Part), [.. change.Location]), new ChangeFacet(new ChangeKind(change.Kind), new ChangeValue(change.Value))),
                    new ChangeJudgement(new ChangeSign(change.Sign), new ChangeVerdict(change.Verdict))))))));
        }

        /// <summary>The <c>operationId</c> of this operation, the first the contracts give; none when they give none.</summary>
        private static OperationId? IdOf(string operation, IReadOnlyList<IdentifiedOperation> named) =>
            named.FirstOrDefault(identified => identified.Key == operation && identified.Id is not null) is { Id: { } id } ? new OperationId(id) : null;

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
                var text = imported.InForce(api).Content;
                return new ContractInForce(text, versions.Identify(text));
            }
            catch (Exception unavailable) when (unavailable is ImportedApiNotFoundException or ContractNotSupportedException)
            // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
            {
                return null;
            }
        }
    }

    /// <summary>A contract file a pull request changes, and what it is.</summary>
    private sealed record ProposedContract(string Text, IdentifiedContract Identified)
    {
        public bool Names(ApiName api) => Identified.Name == api.Value;
    }

    /// <summary>The text of the version in force, and what it is; none when it cannot be read.</summary>
    private sealed record ContractInForce(string Text, IdentifiedContract? Identified)
    {
        // Stryker disable once String : a text in force that cannot be read has no print; any text stands for it, since the print of a proposed version is a digest, never equal to it, and is only compared with prints this same pass or code computes
        public OperationsPrint Print() => new(Identified?.Print ?? string.Empty);
    }
}
