namespace Foundry.Domain.Proposal;

/// <summary>
/// Holds an edited value against the schema of the contract a proposal is designed from (E5.5). The domain sees the
/// contract as text; an adapter knows its format.
/// </summary>
/// <remarks>
/// Kept in Domain on purpose: the proposal receives the conformance as a parameter, and Domain cannot reference Application, so a port declared there could not be named
/// by an aggregate method.
/// </remarks>
public interface IValueConformance
{
    ConformanceFindings Judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit);
}
