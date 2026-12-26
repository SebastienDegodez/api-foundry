namespace Foundry.Application.Access;

/// <summary>The organisations Foundry trusts, by name, and the decisions about them, the most recent first (EP-007).</summary>
public sealed record TrustedForgesViewModel(IReadOnlyList<TrustedForgeViewModel> Forges, IReadOnlyList<ForgeTrustDecisionViewModel> Decisions);

/// <summary>An organisation: its forge, its name, its identifier, the address of its issuer, who declared it and when.</summary>
public sealed record TrustedForgeViewModel(string Forge, string Name, string Organisation, string Issuer, string Person, DateTimeOffset At);

/// <summary>One decision: who, when, which organisation, and whether it declared it or withdrew it.</summary>
public sealed record ForgeTrustDecisionViewModel(string Person, DateTimeOffset At, string Name, string Organisation, bool Declared);
