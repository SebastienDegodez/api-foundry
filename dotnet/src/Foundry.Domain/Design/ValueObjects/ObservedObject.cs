namespace Foundry.Domain.Design;

/// <summary>
/// A JSON object an observed call carries, read once, member by member, for the comparison with its contract (E2.9).
/// Traffic is untrusted (§11 Données): a body over <see cref="Largest"/> characters, or an object that does not close, is
/// not read (<see cref="UnreadableBodyException"/>); at most <see cref="MostMembers"/> of its members are looked at by
/// name, the others counted.
/// </summary>
internal sealed class ObservedObject
{
    internal const int Largest = 1_048_576;
    internal const int MostMembers = 256;
    private const string Opening = "{";

    private readonly JsonMembers members;

    private ObservedObject(JsonMembers members)
    {
        this.members = members;
    }

    /// <summary>The object a JSON value is; none for another JSON value.</summary>
    /// <exception cref="UnreadableBodyException">For a value too large, or an object that does not close.</exception>
    internal static ObservedObject? Read(ExampleValue value)
    {
        if (value.Json.Length > Largest)
        {
            throw new UnreadableBodyException();
        }

        if (!value.Json.StartsWith(Opening, StringComparison.Ordinal))
        {
            return null;
        }

        try
        {
            return new ObservedObject(JsonMembers.Object(value.Json));
        }
        catch (Exception malformed) when (malformed is ArgumentException or IndexOutOfRangeException)
        {
            throw new UnreadableBodyException();
        }
    }

    /// <summary>The value of the member of that name, if it carries one.</summary>
    internal ExampleValue? Member(string name) => members.Member(name) is { } json ? new ExampleValue(json) : null;

    /// <summary>The names of its first <see cref="MostMembers"/> members, in order, unquoted.</summary>
    internal IReadOnlyList<string> Names() => [.. members.Names().Take(MostMembers).Select(name => name[1..^1])];

    /// <summary>How many members it carries beyond <see cref="MostMembers"/>.</summary>
    internal int Beyond() => Math.Max(0, members.Names().Count - MostMembers);
}
