namespace Foundry.Domain.Contract;

/// <summary>What identifies a rule: its identity and its family (E1.9).</summary>
public sealed record RuleDescriptor(RuleIdentity Identity, RuleFamily Family);
