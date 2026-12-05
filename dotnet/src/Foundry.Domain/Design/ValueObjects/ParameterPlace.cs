namespace Foundry.Domain.Design;

/// <summary>Where a parameter goes, as OpenAPI and Arazzo write it (<c>in</c>).</summary>
public sealed record ParameterPlace
{
    private ParameterPlace(string code) => Code = code;

    public static ParameterPlace Path { get; } = new("path");

    public static ParameterPlace Query { get; } = new("query");

    public static ParameterPlace Header { get; } = new("header");

    public static ParameterPlace Cookie { get; } = new("cookie");

    /// <summary>Every place, in the Java declaration order (<c>values()</c>).</summary>
    public static IReadOnlyList<ParameterPlace> Values => new[] { Path, Query, Header, Cookie };

    /// <summary>As OpenAPI and Arazzo write it: <c>path</c>.</summary>
    public string Code { get; }
}
