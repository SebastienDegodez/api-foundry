using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The messages a person reads to know what goes one way, first-class collection: the message of the method, then each one a field names,
/// each once, so that every number stays in its message and one that holds itself ends. How many were left out follows.
/// </summary>
public sealed record GrpcMessages(ValueList<GrpcMessage> Shown, int LeftOut)
{
    /// <summary>The messages a page shows at most.</summary>
    private const int Most = 20;

    public static GrpcMessages Of(GrpcTypes types, string type)
    {
        ArgumentNullException.ThrowIfNull(types);
        var found = AllReached(types.Message, type).ToList();
        return new(found.Take(Most).ToValueList(), Math.Max(0, found.Count - Most));
    }

    /// <summary>The messages a page shows, read one after another, so that who asks for a few never waits for all.</summary>
    internal static IEnumerable<GrpcMessage> Reached(GrpcTypes types, string type) => AllReached(types.Message, type).Take(Most);

    /// <summary>
    /// The message of that name, then those its fields name, then those these name in turn, each once: the fields of a message are read only when who asks
    /// needs a message they name, and each type is looked for once.
    /// </summary>
    internal static IEnumerable<GrpcMessage> AllReached(Func<string, GrpcMessage?> find, string type)
    {
        var (seen, waiting) = (new HashSet<string>(StringComparer.Ordinal), new Queue<IEnumerable<string>>([[type]]));
        foreach (var message in Taken(waiting).SelectMany(names => names).Where(seen.Add).Select(find).OfType<GrpcMessage>())
        {
            waiting.Enqueue(message.Members.Fields.Select(field => field.Type()));
            yield return message;
        }
    }

    private static IEnumerable<IEnumerable<string>> Taken(Queue<IEnumerable<string>> waiting)
    {
        while (waiting.TryDequeue(out var names))
        {
            yield return names;
        }
    }

    /// <summary>The enumerations their fields name, each once.</summary>
    public IEnumerable<GrpcEnumeration> Enumerations(GrpcTypes types) =>
        Shown.SelectMany(message => message.Members.Shown()).Select(field => field.Type()).Distinct(StringComparer.Ordinal).Select(types.Enumeration).OfType<GrpcEnumeration>();
}
