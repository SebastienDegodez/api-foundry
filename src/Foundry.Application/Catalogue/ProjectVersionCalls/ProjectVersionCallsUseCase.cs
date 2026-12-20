using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectVersionCallsCommand"/> (FR-305, FR-303, NFR-02), after <see cref="ProjectApiOperationsUseCase"/>
/// in the same pass: for the most recent comparison of each API the pass kept, the calls of its old and its new version by
/// calling service, as Test design counted them in the window of the staleness threshold that ends at the pass, read
/// through <see cref="IOperationTrafficGateway"/>; a call is of the version the prefix of its path names, else of the version
/// it was counted under (Q4). Kept, dated by the pass, in the internal view of the catalogue. Names and numbers only. Before
/// the first pass of the catalogue, or while it keeps no comparison, it writes nothing.
/// </summary>
public sealed class ProjectVersionCallsUseCase(ICatalogueStoreGateway catalogue, IOperationTrafficGateway traffic)
{
    public async Task HandleAsync(ProjectVersionCallsCommand command, CancellationToken cancellationToken)
    {
        // Before the first pass, or without any comparison, there is nothing to count: the step writes nothing.
        if (await catalogue.ReadAsync(cancellationToken) is not { } kept || !kept.Comparisons.Any())
        {
            return;
        }

        var counted = await traffic.CountedUntilAsync(kept.ProjectedAt, cancellationToken);
        var calls = kept.Comparisons.Latest().SelectMany(comparison => CallsOf(comparison, counted));

        // The write of the internal view is the one write of the step: it takes the stop token, refuses a stop of the host before it writes.
        await catalogue.WriteAsync(kept.WithVersionCalls(VersionCalls.Counted(kept.ProjectedAt, calls)), cancellationToken);
    }

    /// <summary>The calls of each named caller of the two versions this comparison compares, each of the version it called.</summary>
    private static IEnumerable<VersionCall> CallsOf(VersionComparison comparison, IReadOnlyList<ObservedApiTraffic> counted) =>
        counted.Where(api => comparison.Compares(api.Api)).SelectMany(api => api.Operations.SelectMany(operation => operation.Callers.Select(caller =>
            new VersionCall(
                new ApiIdentity(api.Api.Name, comparison.Versions().Called(new OperationKey(operation.Key), api.Api.Version)),
                new ServiceName(caller.Caller),
                caller.Calls))));
}
