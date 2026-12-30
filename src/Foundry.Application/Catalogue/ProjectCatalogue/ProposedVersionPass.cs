using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// The pass of the comparison of the proposed versions (FR-301, NFR-03): each read of <see cref="IProposedVersionSources"/> is
/// asked where, and only when, the comparison needs it, as the domain's lazy delegates ask for it. Holds no port of its own.
/// </summary>
internal static class ProposedVersionPass
{
    /// <summary>
    /// The comparisons of this pass, dated <paramref name="now"/>, starting from those <paramref name="previous"/> kept: for
    /// each repository bound to the team of an API, the pull requests open on it (FR-301, NFR-03); each contract file one of
    /// them changes, read at its head, is a proposed version of the API it names, the first by path order; it is compared
    /// with the text Microcks holds of the version in force, read once a pass, by <c>diff.classifier v1</c>, each change kept
    /// with its verdict, dated by the pass. What is kept, compared again, withdrawn or merged is the rule of
    /// <see cref="VersionComparisons"/>. Whatever fails for one API is told beside the comparisons, those of the others made.
    /// </summary>
    public static Task<ComparedVersionsOfPass> CompareAsync(
        IProposedVersionSources sources,
        IReadOnlyList<BoundApi> apis,
        VersionComparisons previous,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        new Pass(new Forge(sources.OpenOnAsync, sources.ContractsOfAsync, sources.OutcomeOfAsync), sources.IdentifyAsync, sources.InForceAsync, sources.ClassifyAsync, sources.GrpcServicesAsync, sources.GrpcProposalAsync)
            .RunAsync(apis, previous, now, cancellationToken);

    /// <summary>
    /// One pass of the comparisons, which reads the text of each version in force once. The domain asks for some reads through
    /// synchronous delegates, lazily (the shape in force, the end of a pull request, the comparison to make): each of them is
    /// first asked of what this pass already read, and the value it lacks is read, once, before the same question is asked again,
    /// so that the reads are the ones the domain asks for, in its order, never more.
    /// </summary>
    private sealed class Pass(
        Forge forge,
        Func<string, CancellationToken, ValueTask<ProposedVersionIdentity?>> identify,
        Func<ApiIdentity, CancellationToken, ValueTask<ContractDocument>> inForceOf,
        Func<string, string, CancellationToken, ValueTask<CatalogueCompatibility>> classify,
        Func<IReadOnlyList<PullRequestContract>, CancellationToken, ValueTask<IReadOnlyList<string>>> grpcServicesOf,
        Func<ProposedGrpcFiles, CancellationToken, ValueTask<string?>> grpcProposalOf)
    {
        private readonly Dictionary<ApiIdentity, ContractInForce?> inForce = [];
        private readonly List<VersionNotComparedException> failures = [];
        private IReadOnlyList<GrpcServiceName> services = [];

        public async Task<ComparedVersionsOfPass> RunAsync(
            IReadOnlyList<BoundApi> apis, VersionComparisons previous, DateTimeOffset now, CancellationToken cancellationToken)
        {
            services = [.. apis.Where(api => api.ServesGrpc).Select(api => new GrpcServiceName(api.InForce.Name.Value))];
            var compared = new List<VersionComparison>();
            foreach (var repository in apis.SelectMany(api => api.Repositories).Distinct())
            {
                compared.AddRange(await ComparisonsOnAsync(repository, [.. apis.Where(api => api.Repositories.Contains(repository))], previous, now, cancellationToken));
            }

            return new ComparedVersionsOfPass(VersionComparisons.KeptOf(compared, previous), failures);
        }

        /// <summary>
        /// These comparisons, or those <paramref name="kept"/> before when making them fails, whatever the reason: a contract too heavy for
        /// the memory included, its reading then given back. Only the forge that does not answer and the stop of the host go through.
        /// </summary>
        private async Task<IEnumerable<VersionComparison>> OrKeptAsync(PullRequestKey proposal, Func<Task<IEnumerable<VersionComparison>>> compare, VersionComparisons kept)
        {
            try
            {
                return await compare();
            }
            catch (Exception failed) when (failed is not (OperationCanceledException or CatalogueRepositoryUnavailableException))
            {
                failures.Add(new VersionNotComparedException(proposal, failed));
                return kept;
            }
        }

        private async Task<IReadOnlyList<VersionComparison>> ComparisonsOnAsync(
            RepositoryName repository, IReadOnlyList<BoundApi> apis, VersionComparisons previous, DateTimeOffset now, CancellationToken cancellationToken)
        {
            try
            {
                var open = await forge.OpenOn(repository, cancellationToken);
                var compared = new List<VersionComparison>();
                foreach (var pullRequest in open)
                {
                    var key = new PullRequestKey(repository, new PullRequestNumber(pullRequest.Number));
                    compared.AddRange(await OrKeptAsync(key, () => ProposedByAsync(repository, pullRequest, apis, previous, now, cancellationToken), previous.ProposedBy(key)));
                }

                compared.AddRange(await NoLongerOpenOnAsync(
                    repository, previous, [.. open.Select(pullRequest => new PullRequestKey(repository, new PullRequestNumber(pullRequest.Number)))], cancellationToken));
                return compared;
            }
            catch (CatalogueRepositoryUnavailableException)
            {
                return [.. previous.KeptWhileUnreachable(repository)];
            }
        }

        /// <summary>
        /// The comparisons of an open pull request: those of the previous pass as they are while nothing they compared moved,
        /// so that no file is read; otherwise the comparisons of the files read at its head.
        /// </summary>
        private async Task<IEnumerable<VersionComparison>> ProposedByAsync(
            RepositoryName repository, OpenPullRequest open, IReadOnlyList<BoundApi> apis, VersionComparisons previous, DateTimeOffset now, CancellationToken cancellationToken)
        {
            var key = new PullRequestKey(repository, new PullRequestNumber(open.Number));
            var head = new PullRequestHead(open.Address, new CommitId(open.Head));
            if (await UnchangedForAsync(previous, key, head.Commit, apis, cancellationToken) is { } unchanged)
            {
                return unchanged;
            }

            var files = await forge.ContractsOf(repository, open, cancellationToken);
            var proposals = await ProposalsAsync(files.Where(file => !IsProto(file)), cancellationToken);
            var grpc = await GrpcProposalsAsync([.. files.Where(IsProto).OrderBy(file => file.Path, StringComparer.Ordinal)], cancellationToken);
            var pullRequest = new ProposingPullRequest(key, head);
            var previousOfPullRequest = previous.ProposedBy(key);
            var compared = new List<VersionComparison>();
            foreach (var api in apis)
            {
                if (api.ServesGrpc && grpc.Files.Count > 0)
                {
                    compared.AddRange(await OrKeptAsync(
                        key, () => ComparisonsOfServiceAsync(api, pullRequest, grpc, previousOfPullRequest, now, cancellationToken), previousOfPullRequest.Of(api.InForce.Name)));
                }
                else if (proposals.FirstOrDefault(proposal => proposal.Proposes(api)) is { } proposal)
                {
                    compared.AddRange(await OrKeptAsync(
                        key,
                        async () => await ComparisonOfAsync(api, pullRequest, proposal, previousOfPullRequest, now, cancellationToken) is { } comparison ? [comparison] : [],
                        previousOfPullRequest.Of(api.InForce.Name)));
                }
            }

            return compared;
        }

        /// <summary>The comparisons kept as they are, the text of a version in force being read only when the domain asks for its print.</summary>
        private async Task<VersionComparisons?> UnchangedForAsync(
            VersionComparisons previous, PullRequestKey key, CommitId head, IReadOnlyList<BoundApi> apis, CancellationToken cancellationToken)
        {
            while (true)
            {
                var unread = new Misses<ApiIdentity>();
                var unchanged = previous.UnchangedFor(key, head, name =>
                {
                    if (apis.FirstOrDefault(api => api.InForce.Name == name) is not { } bound)
                    {
                        return null;
                    }

                    if (inForce.TryGetValue(bound.InForce, out var known))
                    {
                        return known?.Print();
                    }

                    unread.Add(bound.InForce);
                    return null;
                });
                if (unread.None)
                {
                    return unchanged;
                }

                await InForceAsync(unread.Last, cancellationToken);
            }
        }

        /// <summary>
        /// What became of the pull requests of this repository no longer listed open, as their forge tells it: the domain asks
        /// for the end of each comparison, and the forge is asked once per question, so that each comparison has its own answer,
        /// as the n-th question about a pull request is given the n-th answer read for it.
        /// </summary>
        private async Task<IReadOnlyList<VersionComparison>> NoLongerOpenOnAsync(
            RepositoryName repository, VersionComparisons previous, IReadOnlyCollection<PullRequestKey> open, CancellationToken cancellationToken)
        {
            var ends = new Dictionary<PullRequestKey, List<PullRequestEnd>>();
            while (true)
            {
                var unread = new Misses<PullRequestKey>();
                var asked = new Dictionary<PullRequestKey, int>();
                var ended = previous.NoLongerOpenOn(repository, open, pullRequest =>
                {
                    var rank = asked.GetValueOrDefault(pullRequest);
                    asked[pullRequest] = rank + 1;
                    // Stryker disable once Equality : the forge is asked once per comparison on purpose, as ProposedVersionPassTests pins; a rank past the answers read is never asked
                    if (ends.TryGetValue(pullRequest, out var answers) && rank < answers.Count)
                    {
                        return answers[rank];
                    }

                    unread.Add(pullRequest);
                    return PullRequestEnd.Unknown;
                });
                if (unread.None)
                {
                    return [.. ended];
                }

                foreach (var pullRequest in unread.All)
                {
                    var end = await EndOfAsync(pullRequest, cancellationToken);
                    // Stryker disable once Unary : the forge is asked once per comparison on purpose, as ProposedVersionPassTests pins; an answer counted twice is never read
                    if (!ends.TryAdd(pullRequest, [end]))
                    {
                        ends[pullRequest].Add(end);
                    }
                }
            }
        }

        /// <summary>What became of a pull request no longer listed open, as its forge tells it.</summary>
        private async Task<PullRequestEnd> EndOfAsync(PullRequestKey pullRequest, CancellationToken cancellationToken)
        {
            var (repository, number) = pullRequest;
            return await forge.OutcomeOf(repository, number.Value, cancellationToken) switch
            {
                { State: PullRequestState.Closed } => PullRequestEnd.Closed,
                { State: PullRequestState.Merged, MergedAt: { } mergedAt } => PullRequestEnd.MergedOn(mergedAt),
                _ => PullRequestEnd.Unknown,
            };
        }

        /// <summary>The <c>.proto</c> files the pull request changes, and the services they declare beside those the catalogue holds.</summary>
        private async Task<GrpcProposals> GrpcProposalsAsync(IReadOnlyList<PullRequestContract> files, CancellationToken cancellationToken) =>
            new(files, new GrpcServiceVersions(services, files.Count == 0 ? [] : [.. (await grpcServicesOf(files, cancellationToken)).Select(service => new GrpcServiceName(service))]));

        /// <summary>
        /// The comparison of a gRPC service with what the pull request makes of it: with the next version it adds, a service of another package
        /// (<see cref="GrpcServiceVersions.NextOf"/>), unless it also breaks the version in force, which its clients call today. One comparison
        /// at most, as for any API, which names the other service the pull request touches; none when it changes nothing of it.
        /// </summary>
        private async Task<IEnumerable<VersionComparison>> ComparisonsOfServiceAsync(
            BoundApi api, ProposingPullRequest pullRequest, GrpcProposals grpc, VersionComparisons previousOfPullRequest, DateTimeOffset now, CancellationToken cancellationToken)
        {
            var service = new GrpcServiceName(api.InForce.Name.Value);
            var own = await ComparisonOfServiceAsync(api, pullRequest, new(service, grpc.Files), previousOfPullRequest, now, cancellationToken);
            var proposedBefore = previousOfPullRequest.Of(api.InForce.Name).Select(comparison => comparison.Versions().ProposedAs).OfType<ApiName>().Select(name => new GrpcServiceName(name.Value)).FirstOrDefault();
            var later = grpc.Versions.NextOf(service, proposedBefore);
            if (own?.Breaks() is true)
            {
                return [own.LeavingAside(later is null ? null : new ApiName(later.Value))];
            }

            var next = later is null ? null : await ComparisonOfServiceAsync(api, pullRequest, new(later, grpc.Files), previousOfPullRequest, now, cancellationToken);
            return next is null
                ? new[] { own?.LeavingAside(null) }.OfType<VersionComparison>()
                : [next.LeavingAside(own?.Api())];
        }

        private async Task<VersionComparison?> ComparisonOfServiceAsync(
            BoundApi api, ProposingPullRequest pullRequest, (GrpcServiceName Service, IReadOnlyList<PullRequestContract> Files) proposed, VersionComparisons previousOfPullRequest, DateTimeOffset now, CancellationToken cancellationToken) =>
            await InForceAsync(api.InForce, cancellationToken) is { } current
            && await grpcProposalOf(new ProposedGrpcFiles(current.Text, proposed.Service.Value, proposed.Files), cancellationToken) is { } text
            && await identify(text, cancellationToken) is { } identified
                ? await ComparisonOfAsync(api, pullRequest, new ProposedContract(text, identified), previousOfPullRequest, now, cancellationToken)
                : null;

        private static bool IsProto(PullRequestContract file) => file.Path.EndsWith(".proto", StringComparison.OrdinalIgnoreCase);

        /// <summary>The other contract files the pull request changes, read at its head, by path order, that are an OpenAPI 3.x or an AsyncAPI document, or a GraphQL schema.</summary>
        private async Task<List<ProposedContract>> ProposalsAsync(IEnumerable<PullRequestContract> files, CancellationToken cancellationToken)
        {
            var proposals = new List<ProposedContract>();
            foreach (var content in files.OrderBy(file => file.Path, StringComparer.Ordinal).Select(file => file.Content))
            {
                if (await identify(content, cancellationToken) is { } identified)
                {
                    proposals.Add(new ProposedContract(content, identified));
                }
            }

            return proposals;
        }

        /// <summary>The comparison of a proposed version, as <see cref="VersionComparisons.Decide"/> decides it among those of the previous pass: none when it proposes nothing, the one kept, else a new one, classified only then.</summary>
        private async Task<VersionComparison?> ComparisonOfAsync(
            BoundApi api, ProposingPullRequest pullRequest, ProposedContract proposal, VersionComparisons previousOfPullRequest, DateTimeOffset now, CancellationToken cancellationToken)
        {
            if (await InForceAsync(api.InForce, cancellationToken) is not { } current)
            {
                return null;
            }

            var print = new ComparisonPrint(current.Print(), new OperationsPrint(proposal.Identified.Print));
            var decision = previousOfPullRequest.Decide(api.InForce.Name, print, pullRequest.Head);
            if (!decision.ToCompare)
            {
                return decision.Kept;
            }

            var changes = await ChangesAsync(current, proposal, cancellationToken);
            if (proposal.IsRewritten(api.InForce, changes))
            {
                return null;
            }

            return new VersionComparison(
                new ComparisonSubject(api.InForce.Name, pullRequest),
                new ComparisonOutcome(
                    new ComparisonBasis(proposal.VersionsFrom(api.InForce), print),
                    new ComparisonFindings(ComparisonState.ProposedAt(now), changes)));
        }

        /// <summary>The changes <c>diff.classifier v1</c> gives, grouped by operation, each operation named by its <c>operationId</c> in the proposed contract, else in the contract in force; a channel first as the version in force names it.</summary>
        private async Task<ChangedOperations> ChangesAsync(ContractInForce current, ProposedContract proposal, CancellationToken cancellationToken)
        {
            var classified = await classify(current.Text, proposal.Text, cancellationToken);
            IEnumerable<NamedOperation> proposed = proposal.Identified.Operations.Select(NamedOf);
            IEnumerable<NamedOperation> inForceNamed = current.Identified?.Operations.Select(NamedOf) ?? [];
            return ChangedOperations.ClassifiedBy(
                new Classification(classified.Compatibility),
                () => classified.Changes.Select(ComparedOf),
                [.. proposal.Identified.OfEvents ? inForceNamed.Concat(proposed) : proposed.Concat(inForceNamed), .. classified.Reached.Select(NamedOf), .. classified.Changes.Select(change => new OperationKey(change.Operation)).Where(SchemaElement.IsAMethod).Distinct().Select(MethodNamed)])
                .Beside(UncomparedPlaces.Of([.. classified.NotCompared.Select(UncomparedOf)]));
        }

        private static NamedOperation NamedOf(ProposedVersionOperation operation) =>
            new(new OperationKey(operation.Key), operation.Id is { } id ? new OperationId(id) : null);

        /// <summary>A type of a GraphQL schema or of a gRPC service by its name, and by those of the operations that lead to it: who subscribes to one of them is told.</summary>
        private static NamedOperation NamedOf(CatalogueReachedType type)
        {
            var key = new OperationKey(type.Type);
            return new(key, new OperationId(SchemaElement.Of(key)?.Name ?? type.Type) { Others = [.. type.Operations.Select(SchemaElement.CallOf)] });
        }

        /// <summary>A method of a gRPC service by its name alone, as the catalogue lists it and a team subscribes to it.</summary>
        private static NamedOperation MethodNamed(OperationKey method) => new(method, new OperationId(SchemaElement.CallOf(method.Value)));

        private static UncomparedPlace UncomparedOf(CatalogueUncomparedPlace place) =>
            new(new OperationKey(place.Operation), SiteOf(place.Part, place.Location, place.Kind, place.Value));

        private static ChangeSite SiteOf(string part, IReadOnlyList<string> location, string kind, string value) => new(
            new ChangePlace(new MessagePart(part), [.. location]),
            new ChangeFacet(new ChangeKind(kind), new ChangeValue(value)));

        private static ComparedChange ComparedOf(CatalogueCompatibilityChange change) => new(new OperationKey(change.Operation), new OperationChange(
            SiteOf(change.Part, change.Location, change.Kind, change.Value),
            new ChangeJudgement(new ChangeSign(change.Sign), new ChangeVerdict(change.Verdict))));

        /// <summary>The text Microcks holds of the version in force, read once a pass; none when Microcks holds no contract of it.</summary>
        private async Task<ContractInForce?> InForceAsync(ApiIdentity api, CancellationToken cancellationToken)
        {
            if (!inForce.TryGetValue(api, out var known))
            {
                known = await RetrievedAsync(api, cancellationToken);
                inForce[api] = known;
            }

            return known;
        }

        private async Task<ContractInForce?> RetrievedAsync(ApiIdentity api, CancellationToken cancellationToken)
        {
            try
            {
                var text = (await inForceOf(api, cancellationToken)).Content;
                return new ContractInForce(text, await identify(text, cancellationToken));
            }
            catch (CatalogueContractUnavailableException)
            // Stryker disable once Block : Stryker ends the mutated method with return default, the null this block returns
            {
                return null;
            }
        }
    }

    /// <summary>What a lazy delegate of the domain found unread during one question; filled through <see cref="Add"/> so that the loop asking again reads it after the question.</summary>
    private sealed class Misses<T>
    {
        private readonly List<T> items = [];

        public bool None => items.Count == 0;

        public IReadOnlyList<T> All => items;

        public T Last => items[^1];

        public void Add(T item) => items.Add(item);
    }

    /// <summary>What a pass asks of the forge of a repository: its open pull requests, the contract files one changes, and what became of one.</summary>
    private sealed record Forge(
        Func<RepositoryName, CancellationToken, ValueTask<IReadOnlyList<OpenPullRequest>>> OpenOn,
        Func<RepositoryName, OpenPullRequest, CancellationToken, ValueTask<IReadOnlyList<PullRequestContract>>> ContractsOf,
        Func<RepositoryName, int, CancellationToken, ValueTask<PullRequestOutcome?>> OutcomeOf);

    /// <summary>The <c>.proto</c> files a pull request changes, by path order, and the services they declare.</summary>
    private sealed record GrpcProposals(IReadOnlyList<PullRequestContract> Files, GrpcServiceVersions Versions);

    /// <summary>A contract file a pull request changes, or the contract it makes of a gRPC service, and what it is.</summary>
    private sealed record ProposedContract(string Text, ProposedVersionIdentity Identified)
    {
        /// <summary>Whether it proposes a version of this API: by its name, and written for the same kind of API.</summary>
        public bool Proposes(BoundApi api) => Identified.Name == api.InForce.Name.Value && Identified.OfEvents == api.ServesEvents && Identified.OfGraphQl == api.ServesGraphQl && Identified.OfGrpc == api.ServesGrpc;

        /// <summary>
        /// The version in force and the one it proposes. The next version of a gRPC service has a name of its own; what a pull request makes of the
        /// service itself keeps the version Microcks gives it.
        /// </summary>
        public ComparedVersions VersionsFrom(ApiIdentity inForce)
        {
            if (Identified.OfGrpc && Identified.Name == inForce.Name.Value)
            {
                return new(inForce.Version, inForce.Version);
            }

            return new(inForce.Version, new ApiVersion(Identified.Version)) { ProposedAs = Identified.OfGrpc ? new ApiName(Identified.Name) : null };
        }

        /// <summary>Whether it is the Events contract in force, of the same version, written otherwise: in another version of AsyncAPI.</summary>
        public bool IsRewritten(ApiIdentity inForce, ChangedOperations changes) =>
            Identified.OfEvents && Identified.Version == inForce.Version.Value && changes.AreSilent();
    }

    /// <summary>The text of the version in force, and what it is; none when it cannot be read.</summary>
    private sealed record ContractInForce(string Text, ProposedVersionIdentity? Identified)
    {
        // Stryker disable once String : a text in force that cannot be read has no print; any text stands for it, since the print of a proposed version is a digest, never equal to it, and is only compared with prints this same pass or code computes
        public OperationsPrint Print() => new(Identified?.Print ?? string.Empty);
    }
}
