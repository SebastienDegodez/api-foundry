namespace Foundry.Domain.Contract;

/// <summary>The level a finding is reported at (E1.18): an error or a warning.</summary>
public sealed class RuleLevel
{
    private RuleLevel(string identifier)
    {
        Identifier = identifier;
    }

    public static RuleLevel Error { get; } = new("error");

    public static RuleLevel Warning { get; } = new("warning");

    public string Identifier { get; }
}
