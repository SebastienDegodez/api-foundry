namespace Foundry.Domain.Contract;

/// <summary>What a team sets for a rule in its <c>.foundry/rules/audit.yaml</c> (E1.18): an error, a warning, or off.</summary>
public sealed class RuleSetting
{
    private RuleSetting(string identifier, RuleLevel? level)
    {
        Identifier = identifier;
        Level = level;
    }

    public static RuleSetting Error { get; } = new("error", RuleLevel.Error);

    public static RuleSetting Warning { get; } = new("warning", RuleLevel.Warning);

    public static RuleSetting Disabled { get; } = new("disabled", null);

    public string Identifier { get; }

    /// <summary>The level its findings are reported at; none when the rule is disabled.</summary>
    public RuleLevel? Level { get; }

    /// <summary>The setting written as this text; none when no setting is written so.</summary>
    public static RuleSetting? Named(string text) => new[] { Error, Warning, Disabled }.FirstOrDefault(setting => setting.Identifier == text);

    /// <summary>The setting that reports at this level.</summary>
    public static RuleSetting Of(RuleLevel level) => level == RuleLevel.Error ? Error : Warning;
}
