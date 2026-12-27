using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The divergences Test design counts (<see cref="ApiDivergenceCountsOfDesign"/>), told whether everything they are counted from
/// could be read (<see cref="PublishedDivergenceReading.Whole"/>). The stores skip what they cannot read, for every reader; here they
/// are opened for one reading, so that what this one skips is told with it, a document already skipped by an earlier one included.
/// </summary>
internal sealed class DivergenceCountsToldWhole(TrafficRecords records, DivergenceDecisionsBound bound) : IDesignApiDivergenceCounts
{
    public async ValueTask<IReadOnlyList<PublishedApiDivergenceCount>> CountSinceAsync(DateTimeOffset oldestKept, CancellationToken cancellationToken) =>
        (await ReadSinceAsync(oldestKept, cancellationToken)).Apis;

    public async ValueTask<PublishedDivergenceReading> ReadSinceAsync(DateTimeOffset oldestKept, CancellationToken cancellationToken)
    {
        var whole = true;
        void Skipped(string reason)
        {
            whole = false;
            StoreFiles.Warn(reason);
        }

        var counted = await new ApiDivergenceCountsOfDesign(records.Counts(Skipped), records.Decisions(Skipped), bound).CountSinceAsync(oldestKept, cancellationToken);
        return new(counted, whole);
    }
}
