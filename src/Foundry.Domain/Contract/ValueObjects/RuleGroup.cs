namespace Foundry.Domain.Contract;

/// <summary>A set of audit rules a team may turn on in its <c>.foundry/rules/audit.yaml</c> (E1.18).</summary>
public sealed record RuleGroup
{
    private readonly Func<IReadOnlyList<IAuditRule>> members;

    private RuleGroup(string identifier, Func<IReadOnlyList<IAuditRule>> members) => (Identifier, this.members) = (identifier, members);

    /// <summary>The set every team audits with: references, error responses and expected errors, examples, naming.</summary>
    public static RuleGroup Foundry => new("foundry", () => [new ReferencesRule(), new ErrorResponsesRule(), new ExpectedErrorsRule(), new ExamplesRule(), new NamingRule()]);

    /// <summary>The set inspired by the OWASP API Security Top 10.</summary>
    public static RuleGroup Security => new("security", () => SecurityRules.All);

    /// <summary>The groups, in the order their rules are audited.</summary>
    public static IReadOnlyList<RuleGroup> All => [Foundry, Security];

    public string Identifier { get; }

    /// <summary>The group written as this text; none when no group is named so.</summary>
    public static RuleGroup? Named(string text) => All.FirstOrDefault(group => group.Identifier == text);

    public IReadOnlyList<IAuditRule> Rules() => members();
}
