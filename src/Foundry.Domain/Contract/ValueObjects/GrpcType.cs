namespace Foundry.Domain.Contract;

/// <summary>
/// The type of a field of a message, as a <c>.proto</c> file writes it: how it holds its values, <c>repeated</c>, the type of the keys of a
/// <c>map</c>, or empty for a single value; then the type of each. Two types are read alike when the rules of Protocol Buffers on updating a
/// message say that the former code still reads the field (protobuf.dev, « Updating A Message Type »).
/// </summary>
internal sealed record GrpcType(string Holds, string Item)
{
    private const string Repeated = "repeated";
    private const string Map = "map<";

    /// <summary>As the file writes it: <c>map&lt;string, Money&gt;</c>, <c>repeated Money</c>, <c>Money</c>.</summary>
    internal static GrpcType Of(string written) => written.Split(' ', 2) switch
    {
        [Repeated, var item] => new GrpcType(Repeated, item),
        [var key, var item] => new GrpcType(key[Map.Length..^1], item[..^1]),
        _ => new GrpcType(string.Empty, written),
    };

    /// <summary>The same type, that of its values under the name these give it.</summary>
    internal GrpcType Named(IReadOnlyDictionary<string, string> names) => this with { Item = names.GetValueOrDefault(Item, Item) };

    internal string Written() => Holds switch
    {
        "" => Item,
        Repeated => $"{Repeated} {Item}",
        _ => $"{Map}{Holds}, {Item}>",
    };

    /// <summary>
    /// Whether the former code reads the values of this other type, and the other way round. <paramref name="mine"/> and <paramref name="its"/>
    /// tell what the type of the values of each is on the wire.
    /// </summary>
    internal bool IsReadAs(GrpcType other, WireType mine, WireType its) =>
        mine.IsReadAs(its) && (Holds == other.Holds || HoldsAsMany(other, mine) || HaveKeysAlike(other));

    /// <summary>One value in place of several, or the other way round, each written apart: never numbers, which are packed together.</summary>
    private bool HoldsAsMany(GrpcType other, WireType mine) => !IsMap() && !other.IsMap() && mine.IsWrittenApart();

    private bool HaveKeysAlike(GrpcType other) => IsMap() && other.IsMap() && WireType.Of(Holds).IsReadAs(WireType.Of(other.Holds));

    private bool IsMap() => Holds is not ("" or Repeated);
}
