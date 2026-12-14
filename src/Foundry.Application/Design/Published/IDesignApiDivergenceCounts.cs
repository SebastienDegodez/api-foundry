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
}
