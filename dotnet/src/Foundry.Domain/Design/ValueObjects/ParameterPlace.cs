namespace Foundry.Domain.Design;

/// <summary>Where a parameter goes, as OpenAPI and Arazzo write it (<c>in</c>).</summary>
public enum ParameterPlace
{
    Path,
    Query,
    Header,
    Cookie,
}

/// <summary>The written form of a <see cref="ParameterPlace"/>.</summary>
public static class ParameterPlaceExtensions
{
    /// <summary>As OpenAPI and Arazzo write it: <c>path</c>.</summary>
    public static string Code(this ParameterPlace place) => place.ToString().ToLowerInvariant();
}
