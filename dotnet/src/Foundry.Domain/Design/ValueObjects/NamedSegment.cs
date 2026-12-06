namespace Foundry.Domain.Design;

/// <summary>
/// A path parameter of a pattern (<c>{orderId}</c>): it takes any non-empty segment; its name and where the name comes
/// from (E2.8).
/// </summary>
public sealed record NamedSegment(ParameterName Name, NamingOrigin Origin) : IPatternSegment
{
    public string Text => "{" + Name.Value + "}";

    public bool Fits(PathSegment segment) => segment.Text.Length != 0;

    public NamedSegment? Named() => this;

    public bool Corrects(IPatternSegment proposed) => proposed.Named() is not null;

    internal NamedSegment Ranked(int rank) => new(Name.Ranked(rank), Origin);
}
