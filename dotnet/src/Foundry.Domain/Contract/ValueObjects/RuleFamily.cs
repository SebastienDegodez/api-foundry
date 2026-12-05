namespace Foundry.Domain.Contract;

/// <summary>The family of an audit rule (E1.9): what a finding of it is about.</summary>
public sealed record RuleFamily
{
    private RuleFamily(string identifier) => Identifier = identifier;

    public static RuleFamily Validity => new("validity");

    public static RuleFamily ErrorResponses => new("error-responses");

    public static RuleFamily Examples => new("examples");

    public static RuleFamily Naming => new("naming");

    public static RuleFamily Security => new("security");

    public string Identifier { get; }
}
