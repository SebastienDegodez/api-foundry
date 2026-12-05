namespace Foundry.Domain.Contract;

/// <summary>The family of an audit rule (E1.9): what a finding of it is about.</summary>
public sealed class RuleFamily
{
    private RuleFamily(string identifier)
    {
        Identifier = identifier;
    }

    public static RuleFamily Validity { get; } = new("validity");

    public static RuleFamily ErrorResponses { get; } = new("error-responses");

    public static RuleFamily Examples { get; } = new("examples");

    public static RuleFamily Naming { get; } = new("naming");

    public static RuleFamily Security { get; } = new("security");

    public string Identifier { get; }
}
