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

    /// <summary>The message of that name, then those its fields name, then those these name in turn, each once.</summary>
    internal static IEnumerable<GrpcMessage> AllReached(Func<string, GrpcMessage?> find, string type)
    {
        var (seen, waiting) = (new HashSet<string>(StringComparer.Ordinal), new Queue<string>([type]));
        while (Next(find, waiting, seen) is { } message)
        {
            yield return message;
            message.Members.Fields.Select(field => field.Type()).Where(next => !seen.Contains(next)).ToList().ForEach(waiting.Enqueue);
        }
    }

    private static GrpcMessage? Next(Func<string, GrpcMessage?> find, Queue<string> waiting, HashSet<string> seen) =>
        Taken(waiting).Select(find).OfType<GrpcMessage>().FirstOrDefault(message => seen.Add(message.Name()));

    private static IEnumerable<string> Taken(Queue<string> waiting)
    {
        while (waiting.TryDequeue(out var name))
        {
            yield return name;
        }
    }

    /// <summary>The enumerations their fields name, each once.</summary>
    public IEnumerable<GrpcEnumeration> Enumerations(GrpcTypes types) =>
        Shown.SelectMany(message => message.Members.Shown()).Select(field => field.Type()).Distinct(StringComparer.Ordinal).Select(types.Enumeration).OfType<GrpcEnumeration>();
}
