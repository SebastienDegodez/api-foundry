namespace Foundry.Domain.Design;

/// <summary>
/// The exchanges each observed value was seen in (E4.7), dictionary by dictionary: each value is counted under the
/// dictionary it is proposed to, so the tally holds at most one <see cref="DictionaryValueTally"/> per dictionary of the
/// team folder, whatever field paths the untrusted bodies name; a busy field or a map keyed by identifiers never keeps
/// another dictionary's values from being counted.
/// </summary>
internal sealed class ObservedValueTally
{
    private readonly OrderedDictionary<string, DictionaryValueTally> dictionaries = [];

    internal void Observe(DictionaryFile dictionary, TrafficValue value)
    {
        if (!dictionaries.TryGetValue(dictionary.File, out var tally))
        {
            tally = new DictionaryValueTally();
            dictionaries[dictionary.File] = tally;
        }

        tally.Observe(value);
    }

    internal IEnumerable<ObservedValueCount> Counts() => dictionaries.Values.SelectMany(tally => tally.Counts());
}
