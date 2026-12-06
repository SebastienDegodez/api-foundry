namespace Foundry.Domain.Design;

/// <summary>
/// What one value observed in a body is, as <c>schema.inference v1</c> reads it (PRD §8): a JSON type, written as
/// JSON Schema writes it, or a string its sender masked (E2.15), which proves a presence, never a type.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720", Justification = "The members are the JSON Schema type names they write.")]
public enum ObservedKind
{
    Object,
    Array,
    String,
    Integer,
    Number,
    Boolean,
    Null,
    Masked,
}

/// <summary>The written form of an <see cref="ObservedKind"/>.</summary>
public static class ObservedKindExtensions
{
    /// <summary>The type as JSON Schema writes it: <c>integer</c>.</summary>
    public static string Type(this ObservedKind kind) => kind.ToString().ToLowerInvariant();

    /// <summary>Whether it tells a type: every kind but a masked value.</summary>
    internal static bool Typed(this ObservedKind kind) => kind != ObservedKind.Masked;

    /// <summary>Whether it is a type two of which conflict: neither <c>null</c> nor a masked value.</summary>
    internal static bool Definite(this ObservedKind kind) => kind.Typed() && kind != ObservedKind.Null;
}
