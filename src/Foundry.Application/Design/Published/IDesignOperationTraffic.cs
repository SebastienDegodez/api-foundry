namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (FR-103, NFR-02, EP-001-S11): the calls of each operation of each API, and the
/// calls each field of the body of its request appears in, counted by every replica in the hours still in the window that
/// starts at <paramref name="oldestKept"/>, as plain records.
/// Implemented by <see cref="OperationTrafficOfDesign"/>.
/// </summary>
public interface IDesignOperationTraffic
{
    ValueTask<IReadOnlyList<PublishedApiOperationCalls>> CountSinceAsync(DateTimeOffset oldestKept, CancellationToken cancellationToken);
}
