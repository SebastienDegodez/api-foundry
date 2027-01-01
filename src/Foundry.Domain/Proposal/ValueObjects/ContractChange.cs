namespace Foundry.Domain.Proposal;

/// <summary>
/// What a pull request that belongs to no proposal changes in a contract file (E1.9, E2.10): its correction after an
/// audit, its update to the traffic, or the evolution an agent proposed (FR-204).
/// </summary>
public enum ContractChange
{
    Correction,
    Update,
    Evolution,
}

/// <summary>The written form of a <see cref="ContractChange"/>.</summary>
public static class ContractChanges
{
    /// <summary>The text of the change: <c>correction</c>.</summary>
    public static string Text(this ContractChange change) => change.ToString().ToLowerInvariant();

    /// <summary>The change written this way; refused with <see cref="ArgumentException"/> otherwise.</summary>
    public static ContractChange WithText(string text)
    {
        // Stryker disable once String : exception message, the API answers with the reason code (Sebastien, 2026-12-06)
        return Enum.GetValues<ContractChange>().Cast<ContractChange?>().FirstOrDefault(change => change!.Value.Text() == text)
            ?? throw new ArgumentException("Not a contract change: " + text);
    }
}
