namespace Foundry.Domain.Design;

/// <summary>
/// What an example's values keep while they are resolved: each value with its origin and each note on them, in the
/// order the designer meets them (E1.8).
/// </summary>
internal sealed class ValueRecorder
{
    private readonly List<ValueTrace> values = [];
    private readonly List<ValueNote> notes = [];

    internal ExampleValue Record(ValuePath path, ResolvedValue resolved)
    {
        values.Add(new ValueTrace(path, resolved));
        return resolved.Value;
    }

    /// <summary>
    /// The value a technique sets at <paramref name="path"/>, in place of the value resolved there, if any; after the
    /// others otherwise.
    /// </summary>
    internal ExampleValue Replace(ValuePath path, ResolvedValue resolved)
    {
        var trace = new ValueTrace(path, resolved);
        var index = values.Select(value => value.Path).ToList().IndexOf(path);
        if (index < 0)
        {
            values.Add(trace);
            return resolved.Value;
        }
        values[index] = trace;
        return resolved.Value;
    }

    /// <summary>The value at <paramref name="path"/> in place of the one resolved there, whose notes no longer hold.</summary>
    internal ExampleValue Settle(ValuePath path, ResolvedValue resolved)
    {
        notes.RemoveAll(note => note.Path == path);
        return Replace(path, resolved);
    }

    /// <summary>
    /// What was recorded at the path of a header and within it, as the one text the request sends there, its origin the first
    /// one found: a header holds no list a path could enter; nothing when it sends none (#965).
    /// </summary>
    internal void Sent(ValuePath header, string? text)
    {
        var within = values.Where(trace => trace.Path.IsWithin(header)).ToList();
        values.RemoveAll(within.Contains);
        if (text is not null)
        {
            Record(header, new ResolvedValue(new ExampleValue(JsonText.Quoted(text)), within[0].Resolved.Origin));
        }
    }

    /// <summary>The value already recorded at the first of these paths that has one.</summary>
    internal ResolvedValue? Recorded(IReadOnlyList<ValuePath> paths) =>
        paths.SelectMany(path => values.Where(trace => trace.Path.Equals(path))).FirstOrDefault()?.Resolved;

    internal void Note(ValuePath path, string reason) => notes.Add(new ValueNote(path, reason));

    internal ValueTraces Traces() => new(values, notes);
}
