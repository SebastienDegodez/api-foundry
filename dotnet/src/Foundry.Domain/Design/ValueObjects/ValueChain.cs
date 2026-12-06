namespace Foundry.Domain.Design;

/// <summary>
/// The sources of PRD §9, in rank order, and the path parameter values the examples of one design already took
/// (<see cref="DispatchKeys"/>): a path parameter takes a value no other example of its operation took (PRD §5).
/// </summary>
internal sealed class ValueChain
{
    private readonly IReadOnlyList<IValueSource> sources;
    private readonly DispatchKeys keys;

    private ValueChain(IEnumerable<IValueSource> sources, DispatchKeys keys)
    {
        this.sources = [.. sources.OrderBy(source => source.Rank)];
        this.keys = keys;
    }

    internal static ValueChain Of(IEnumerable<IValueSource> sources) => new(sources, new DispatchKeys());

    /// <summary>The same chain with one more source, placed by its rank.</summary>
    internal ValueChain With(IValueSource source) => new(sources.Append(source), keys);

    /// <summary>The same sources, no path parameter value taken yet: a new design.</summary>
    internal ValueChain Renewed() => new(sources, new DispatchKeys());

    /// <summary>The same sources and a copy of the values taken: a trial design.</summary>
    internal ValueChain Trial() => new(sources, keys.Copy());

    /// <summary>Takes every path parameter value the trial took.</summary>
    internal void Adopt(ValueChain trial) => keys.Adopt(trial.keys);

    /// <summary>The value a technique set on a field, taken when it is a path parameter.</summary>
    internal void Take(ValueField field, ExampleValue value)
    {
        if (field.IsPathParameter())
        {
            keys.Take(field, value);
        }
    }

    /// <summary>
    /// The first value a source gives the field; for a path parameter, the first value its operation's examples did
    /// not take yet: the resolved one, then the sources' other values, then a numbered one. Only the sources
    /// <paramref name="asked"/> admits are asked.
    /// </summary>
    internal ResolvedValue? Resolve(ValueField field, Func<IValueSource, bool> asked)
    {
        var askedSources = sources.Where(asked).ToList();
        var first = askedSources.Select(source => source.ValueOf(field)).FirstOrDefault(value => value is not null);
        return field.IsPathParameter() ? keys.Claim(field, first, askedSources.SelectMany(source => source.AlternativesOf(field))) : first;
    }
}
