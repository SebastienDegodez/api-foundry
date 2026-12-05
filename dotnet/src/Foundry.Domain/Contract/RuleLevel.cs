namespace Foundry.Domain.Contract;

/// <summary>The level a finding is reported at (E1.18): an error or a warning.</summary>
public sealed record RuleLevel
{
    private RuleLevel(string identifier) => Identifier = identifier;

    public static RuleLevel Error => new("error");

    public static RuleLevel Warning => new("warning");

    public string Identifier { get; }
}
