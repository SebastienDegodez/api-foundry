namespace Foundry.Domain.Design;

/// <summary>
/// The members of an observed JSON object, by name, in the order they came; a name repeated keeps its first value. It
/// holds the map <see cref="BodyReader"/> built, read only, never copied.
/// </summary>
internal sealed class BodyMembers
{
    private readonly IReadOnlyDictionary<string, IBodyValue> members;

    internal BodyMembers(OrderedDictionary<string, IBodyValue> members)
    {
        this.members = members;
    }

    internal void ForEach(Action<string, IBodyValue> action)
    {
        foreach (var (name, value) in members)
        {
            action(name, value);
        }
    }
}
