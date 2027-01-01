namespace Foundry.Domain.Contract;

/// <summary>
/// How a value is written on the wire: numbers of the same writing are read as one another, as far as the former code can hold them; an
/// enumeration is written as an integer; a text and bytes are written alike, and a message as the bytes of its fields.
/// </summary>
internal sealed record WireType(string Writing, string Name)
{
    private const string Integer = "integer";
    private const string Boolean = "bool";
    private const string Text = "text";
    private const string Message = "message";
    private const string Enumeration = "enumeration";

    private static readonly Dictionary<string, string> Writings = new(StringComparer.Ordinal)
    {
        ["int32"] = Integer,
        ["int64"] = Integer,
        ["uint32"] = Integer,
        ["uint64"] = Integer,
        [Boolean] = Integer,
        ["sint32"] = "signed integer",
        ["sint64"] = "signed integer",
        ["fixed32"] = "four bytes",
        ["sfixed32"] = "four bytes",
        ["fixed64"] = "eight bytes",
        ["sfixed64"] = "eight bytes",
        ["float"] = "float",
        ["double"] = "double",
        ["string"] = Text,
        ["bytes"] = Text,
    };

    /// <summary>The type of this name, that of a message when no other one bears it.</summary>
    internal static WireType Of(string name) => new(Writings.GetValueOrDefault(name, Message), name);

    /// <summary>The enumeration of this name.</summary>
    internal static WireType OfEnumeration(string name) => new(Enumeration, name);

    /// <summary>Whether the former code reads a value of this type as one of the other, and the other way round; two messages, or two enumerations, are two meanings.</summary>
    internal bool IsReadAs(WireType other) => (Writing == other.Writing && (Name == other.Name || !IsDeclared())) || Embeds(other) || other.Embeds(this);

    /// <summary>Whether several values are written one by one.</summary>
    internal bool IsWrittenApart() => Writing is Text or Message;

    private bool IsDeclared() => Writing is Message or Enumeration;

    /// <summary>Whether this type is written as the other one: an enumeration as an integer, a message as bytes.</summary>
    private bool Embeds(WireType other) => (Writing == Enumeration && other.Writing == Integer && other.Name != Boolean) || (Writing == Message && other.Name == "bytes");
}
