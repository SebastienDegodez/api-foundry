using System.Security.Cryptography;
using System.Text;

namespace Foundry.Infrastructure.Checks;

/// <summary>
/// The values built from the last texts asked for, the least recently used one leaving first once more are kept. A text is
/// kept under its SHA-256 digest, not as itself: a contract of megabytes weighs 64 characters here. Safe across threads; a
/// value is built outside the lock, so two first asks of one text may build it twice, the first one built being kept.
/// </summary>
internal sealed class RecentlyUsed<TValue>(int capacity)
{
    private readonly Dictionary<string, LinkedListNode<KeyValuePair<string, TValue>>> kept = new(StringComparer.Ordinal);
    private readonly LinkedList<KeyValuePair<string, TValue>> recency = new();
    private readonly Lock gate = new();

    /// <summary>The value kept for the text, now the most recently used; built from the text when none is kept.</summary>
    internal TValue Get(string text, Func<string, TValue> build)
    {
        var key = Digest(text);
        lock (gate)
        {
            if (Used(key) is { } found)
            {
                return found.Value;
            }
        }

        var value = build(text);
        lock (gate)
        {
            if (Used(key) is { } raced)
            {
                return raced.Value;
            }

            kept[key] = recency.AddLast(new KeyValuePair<string, TValue>(key, value));
            if (recency.First is { } oldest && recency.Count > capacity)
            {
                recency.RemoveFirst();
                kept.Remove(oldest.Value.Key);
            }
        }

        return value;
    }

    /// <summary>The keys kept, the least recently used first.</summary>
    internal IReadOnlyList<string> Keys()
    {
        lock (gate)
        {
            return [.. recency.Select(entry => entry.Key)];
        }
    }

    /// <summary>The entry kept under the key, moved to the most recently used end; called under the lock.</summary>
    private KeyValuePair<string, TValue>? Used(string key)
    {
        if (!kept.TryGetValue(key, out var node))
        {
            return null;
        }

        recency.Remove(node);
        recency.AddLast(node);
        return node.Value;
    }

    private static string Digest(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
