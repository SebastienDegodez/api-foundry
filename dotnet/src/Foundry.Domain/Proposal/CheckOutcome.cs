namespace Foundry.Domain.Proposal;

/// <summary>
/// The outcome of one check: failed when a finding fails, flagged when its findings only flag, passed otherwise
/// (E1.10).
/// </summary>
public enum CheckOutcome
{
    Passed,
    Flagged,
    Failed,
}
