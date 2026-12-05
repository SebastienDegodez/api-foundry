namespace Foundry.Domain.Design;

/// <summary>
/// An observed JSON body read member by member for the fields a contract declares (E2.16): its root read once, the object
/// of a member only when a field below it is read. Traffic is untrusted: a body Foundry cannot read as a JSON object
/// carries no field, and a read never fails.
/// </summary>
internal sealed class ObservedDocument
{
    internal static readonly ObservedDocument Empty = new(JsonMembers.Of(""));

    private readonly JsonMembers members;

    private ObservedDocument(JsonMembers members)
    {
        this.members = members;
    }

    internal static ObservedDocument Of(string json)
    {
        try
        {
            return new ObservedDocument(JsonMembers.Of(json));
        }
        catch (Exception malformed) when (malformed is IndexOutOfRangeException or ArgumentOutOfRangeException)
        {
            return Empty;
        }
    }

    /// <summary>Whether the call carried this body, readable or not.</summary>
    internal bool Carried() => !ReferenceEquals(this, Empty);

    /// <summary>The value at that path of the body, if it carries one; null otherwise.</summary>
    internal ExampleValue? At(FieldPath path)
    {
        var member = members.Member(path.Head());
        if (member is null)
        {
            return null;
        }

        return path.Tail().IsRoot() ? new ExampleValue(member) : Of(member).At(path.Tail());
    }
}
