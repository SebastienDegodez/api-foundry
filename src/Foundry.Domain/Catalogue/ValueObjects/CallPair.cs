namespace Foundry.Domain.Catalogue;

/// <summary>The call in C# before a breaking change and after it (FR-304, FR-410); none after an operation removed.</summary>
public sealed record CallPair(string Before, string? After)
{
    /// <summary>The calls written: before, and after when there is one.</summary>
    internal IEnumerable<string> Texts() => After is null ? [Before] : [Before, After];
}
