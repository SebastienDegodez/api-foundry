using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the conformance of an edited value to the contract's schema (E5.5) until it has an adapter. Fails closed:
/// the conformance is not judged (501), never answered as conforming.
/// </summary>
public sealed class PendingValueConformance : IValueConformance
{
    public ConformanceFindings Judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit) =>
        throw new AdapterNotPortedException("schema conformance of an edited value");
}
