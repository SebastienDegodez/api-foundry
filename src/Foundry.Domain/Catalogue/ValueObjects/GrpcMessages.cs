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
        var (seen, found) = (new HashSet<string>(StringComparer.Ordinal), new List<GrpcMessage>());
        var waiting = new Queue<string>([type]);
        while (waiting.TryDequeue(out var name))
        {
            Read(types.Message(name), found, waiting, seen);
        }

        return new(found.Take(Most).ToValueList(), Math.Max(0, found.Count - Most));
    }

    private static void Read(GrpcMessage? message, List<GrpcMessage> found, Queue<string> waiting, HashSet<string> seen)
    {
        if (message is null || !seen.Add(message.Name()))
        {
            return;
        }

        found.Add(message);
        foreach (var field in message.Members.Fields.Where(field => !seen.Contains(field.Type())))
        {
            waiting.Enqueue(field.Type());
        }
    }

    /// <summary>The enumerations their fields name, each once.</summary>
    public IEnumerable<GrpcEnumeration> Enumerations(GrpcTypes types) =>
        Shown.SelectMany(message => message.Members.Shown()).Select(field => field.Type()).Distinct(StringComparer.Ordinal).Select(types.Enumeration).OfType<GrpcEnumeration>();
}
