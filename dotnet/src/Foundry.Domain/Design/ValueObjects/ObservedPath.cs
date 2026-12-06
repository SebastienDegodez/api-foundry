namespace Foundry.Domain.Design;

/// <summary>A path as a call observed it, without its query (<c>/orders/C-1042</c>) (E2.8).</summary>
public sealed record ObservedPath(string Value)
{
    private const char Separator = '/';

    internal PathSegments Segments() => new(Value.Split(Separator).Select(text => new PathSegment(text)));
}
