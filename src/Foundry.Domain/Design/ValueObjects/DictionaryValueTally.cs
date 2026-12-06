namespace Foundry.Domain.Design;

/// <summary>
/// The exchanges each value proposed to one dictionary was seen in (E4.7), at most <see cref="Most"/> different values.
/// The values seen only once wait in the order first seen: when the tally is full, the oldest of them is forgotten to
/// count a new value, so that unique values, identifiers or timestamps, never keep a value seen again and again from
/// being counted; a new value is not counted only while every counted one was seen at least twice. Each observation
/// costs the same, whatever the tally holds.
/// </summary>
internal sealed class DictionaryValueTally
{
    internal const int Most = 1_000;

    private readonly OrderedDictionary<TrafficValue, int> counts = [];
    private readonly OrderedDictionary<TrafficValue, bool> seenOnce = [];

    internal void Observe(TrafficValue value)
    {
        if (counts.TryGetValue(value, out int count))
        {
            counts[value] = count + 1;
            seenOnce.Remove(value);
            return;
        }

        if (counts.Count >= Most && seenOnce.Count != 0)
        {
            counts.Remove(seenOnce.GetAt(0).Key);
            seenOnce.RemoveAt(0);
        }

        if (counts.Count < Most)
        {
            counts[value] = 1;
            seenOnce[value] = true;
        }
    }

    internal IEnumerable<ObservedValueCount> Counts() => counts.Select(counted => new ObservedValueCount(counted.Key, counted.Value));
}
