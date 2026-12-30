namespace Foundry.Domain.Contract;

/// <summary>The type a person follows the findings by (E1.9): several families of rules may share one.</summary>
public sealed record FindingType
{
    private FindingType(string identifier) => Identifier = identifier;

    public static FindingType Security => new("security");

    public static FindingType Design => new("design");

    /// <summary>Every type, in the order they are shown.</summary>
    public static IReadOnlyList<FindingType> All => [Security, Design];

    public string Identifier { get; }
}
