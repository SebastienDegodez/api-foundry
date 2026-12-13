namespace Foundry.Domain.Catalogue;

/// <summary>The method and the path of an operation of a proposed contract (<c>POST</c>, <c>/points</c>).</summary>
public sealed record ShapeRoute(string Method, string Path);
