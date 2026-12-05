namespace Foundry.Domain.Contract;

/// <summary>What a finding points at: an operation (<c>POST /orders</c>) or a component (<c>#/components/schemas/Order</c>).</summary>
public sealed class SiteKind
{
    private SiteKind(string identifier)
    {
        Identifier = identifier;
    }

    public static SiteKind Operation { get; } = new("operation");

    public static SiteKind Component { get; } = new("component");

    public string Identifier { get; }
}
