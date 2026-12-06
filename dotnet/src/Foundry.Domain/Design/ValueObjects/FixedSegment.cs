namespace Foundry.Domain.Design;

/// <summary>A segment of a pattern that a path holds as is (<c>orders</c>).</summary>
public sealed record FixedSegment(PathSegment Segment) : IPatternSegment
{
    public string Text => Segment.Text;

    public bool Fits(PathSegment segment) => Segment.Equals(segment);

    public NamedSegment? Named() => null;

    public bool Corrects(IPatternSegment proposed) => proposed.Named() is not null || proposed.Text == Text;
}
