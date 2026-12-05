namespace Foundry.Domain.Contract;

/// <summary>A <c>$ref</c> a contract writes: its target as written, and where (E1.9).</summary>
public sealed record Reference(string Target, Location Location)
{
    private const string LocalPrefix = "#/";

    /// <summary>Whether it points into the document itself (<c>#/components/schemas/Order</c>).</summary>
    public bool IsLocal() => Target.StartsWith(LocalPrefix, StringComparison.Ordinal);
}
