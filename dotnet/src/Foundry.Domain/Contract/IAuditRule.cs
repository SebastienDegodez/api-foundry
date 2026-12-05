namespace Foundry.Domain.Contract;

/// <summary>
/// A deterministic, versioned audit rule (E1.9): pure, no clock, no I/O. Its level is the one it is reported at unless a
/// team sets another (E1.18).
/// </summary>
public interface IAuditRule
{
    RuleDescriptor Descriptor { get; }

    RuleLevel Level { get; }

    /// <summary>The OWASP API Top 10 category a security rule is inspired by (E1.18); none for the other rules.</summary>
    OwaspCategory? Category => null;

    /// <summary>What it sees in a contract, in contract order; none when the contract is right.</summary>
    IReadOnlyList<Observation> Observe(ContractOutline contract);
}
