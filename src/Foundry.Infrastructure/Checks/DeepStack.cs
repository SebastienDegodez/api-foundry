using System.Runtime.ExceptionServices;
using System.Text.Json.Nodes;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// Runs what goes one call deeper at each level of a schema, references followed, as the library does when it builds one: a
/// contract whose schemas refer to one another in a chain of thousands would overflow the stack, which ends the process.
/// </summary>
internal static class DeepStack
{
    /// <summary>The levels any thread has room for.</summary>
    private const int Shallow = 250;

    /// <summary>What a level takes at most, several times what was measured.</summary>
    private const int BytesPerLevel = 4096;

    private const int Smallest = 16 * 1024 * 1024;

    /// <summary>The levels of this tree if it were one chain, the longest there can be: every object of it counts.</summary>
    internal static int Levels(JsonNode tree) => Count(tree, node => node is JsonObject);

    internal static int Nodes(JsonNode? tree) => Count(tree, _ => true);

    /// <summary>What this builds, on a stack that has room for these levels; what it throws is thrown to the caller.</summary>
    internal static T For<T>(int levels, Func<T> build)
    {
        if (levels <= Shallow)
        {
            return build();
        }

        var built = default(T);
        ExceptionDispatchInfo? failure = null;
        var room = Math.Max(Smallest, (int)Math.Min((long)levels * BytesPerLevel, int.MaxValue / 2));
        var thread = new Thread(
            () =>
            {
                try
                {
                    built = build();
                }
                catch (Exception thrown)
                {
                    failure = ExceptionDispatchInfo.Capture(thrown);
                }
            },
            room);
        thread.Start();
        thread.Join();
        failure?.Throw();
        return built!;
    }

    private static int Count(JsonNode? tree, Predicate<JsonNode?> counts)
    {
        var pending = new Stack<JsonNode?>([tree]);
        var count = 0;
        while (pending.TryPop(out var node))
        {
            count += counts(node) ? 1 : 0;
            foreach (var child in node switch { JsonObject members => members.Select(member => member.Value), JsonArray items => items, _ => Enumerable.Empty<JsonNode?>() })
            {
                pending.Push(child);
            }
        }

        return count;
    }
}
