namespace Foundry.Domain.Proposal;

/// <summary>
/// What a pull request that belongs to no proposal changes in a contract file (E1.9, E2.10): its correction after an
/// audit, or its update to the traffic.
/// </summary>
public enum ContractChange
{
    Correction,
    Update,
}

/// <summary>The written form of a <see cref="ContractChange"/>.</summary>
public static class ContractChanges
{
    /// <summary>The text of the change: <c>correction</c>.</summary>
    public static string Text(this ContractChange change) => change.ToString().ToLowerInvariant();
}
