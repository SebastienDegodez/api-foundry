namespace Foundry.Domain.Contract;

/// <summary>The family of an audit rule (E1.9): what a finding of it is about.</summary>
public sealed record RuleFamily
{
    private RuleFamily(string identifier, FindingType type) => (Identifier, Type) = (identifier, type);

    public static RuleFamily Validity => new("validity", FindingType.Design);

    public static RuleFamily ErrorResponses => new("error-responses", FindingType.Design);

    public static RuleFamily Examples => new("examples", FindingType.Design);

    public static RuleFamily Naming => new("naming", FindingType.Design);

    public static RuleFamily Security => new("security", FindingType.Security);

    public string Identifier { get; }

    /// <summary>The type its findings are followed by.</summary>
    public FindingType Type { get; }
}
