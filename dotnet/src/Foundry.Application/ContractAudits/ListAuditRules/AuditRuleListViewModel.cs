namespace Foundry.Application.ContractAudits;

/// <summary>The rules a team space audits with: its ruleset and each rule with its family, setting and OWASP category.</summary>
public sealed record AuditRuleListViewModel(string Ruleset, IReadOnlyList<AuditRuleRowViewModel> Rules);

/// <summary>One rule of the ruleset; its category is empty for a rule that has none.</summary>
public sealed record AuditRuleRowViewModel(string Rule, int Version, string Family, string Setting, string Category);
