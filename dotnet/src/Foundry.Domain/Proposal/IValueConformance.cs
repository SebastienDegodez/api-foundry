namespace Foundry.Domain.Proposal;

/// <summary>
/// Holds an edited value against the schema of the contract a proposal is designed from (E5.5). The domain sees the
/// contract as text; an adapter knows its format.
/// </summary>
public interface IValueConformance
{
    ConformanceFindings Judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit);
}
