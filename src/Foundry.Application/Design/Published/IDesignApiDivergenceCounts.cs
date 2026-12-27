using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (FR-102, NFR-02, E2.6, EP-001-S10): the divergences counted of each API by every
/// replica of every team space, in the hours still in the window that starts at <paramref name="oldestKept"/>, as plain
/// records. Implemented by <see cref="ApiDivergenceCountsOfDesign"/>.
/// </summary>
public interface IDesignApiDivergenceCounts
{
    ValueTask<IReadOnlyList<PublishedApiDivergenceCount>> CountSinceAsync(DateTimeOffset oldestKept, CancellationToken cancellationToken);

    /// <summary>The same divergences, told whether everything they are counted from was read; whole where nothing tells what was skipped.</summary>
    async ValueTask<PublishedDivergenceReading> ReadSinceAsync(DateTimeOffset oldestKept, CancellationToken cancellationToken) =>
        new(await CountSinceAsync(oldestKept, cancellationToken), Whole: true);
}

/// <summary>
/// The divergences counted of each API, and whether every count and every decision of the team spaces could be read: when not, these
/// numbers may miss some, and an API with traffic may be missing.
/// </summary>
public sealed record PublishedDivergenceReading(IReadOnlyList<PublishedApiDivergenceCount> Apis, bool Whole);
