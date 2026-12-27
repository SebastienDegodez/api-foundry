using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The sources of PRD §9, in rank order, and the path parameter values the examples of one design already took
/// (<see cref="DispatchKeys"/>): a path parameter takes a value no other example of its operation took (PRD §5).
/// </summary>
internal sealed class ValueChain
{
    private readonly IReadOnlyList<IValueSource> sources;
    private readonly PathParameterChoice choice;

    private ValueChain(IEnumerable<IValueSource> sources, PathParameterChoice choice)
    {
        this.sources = [.. sources.OrderBy(source => source.Rank)];
        this.choice = choice;
    }

    internal static ValueChain Of(IEnumerable<IValueSource> sources) => new(sources, PathParameterChoice.New());

    /// <summary>The same chain with one more source, placed by its rank.</summary>
    internal ValueChain With(IValueSource source) => new(sources.Append(source), choice);

    /// <summary>The same sources, no path parameter value taken yet: a new design.</summary>
    internal ValueChain Renewed() => new(sources, PathParameterChoice.New());

    /// <summary>The same sources and a copy of the values taken: a trial design.</summary>
    internal ValueChain Trial() => new(sources, choice.Trial());

    /// <summary>The same sources and values taken, for an example nothing but its path tells apart: its path parameters are drawn again rather than shared.</summary>
    internal ValueChain Alone() => new(sources, choice with { Alone = true });

    /// <summary>Keeps the request an example of the operation sends; whether no example of it sent the same one before.</summary>
    internal bool Send(OperationKey operation, ExampleRequest request) => choice.Keys.Send(operation, request);

    /// <summary>The value a named example of the contract gives a path parameter, taken.</summary>
    internal void Serve(ValueField field, ExampleValue value)
    {
        if (field.IsPathParameter())
        {
            choice.Keys.Serve(field, value);
        }
    }

    /// <summary>Whether a named example of the contract takes the value at that path parameter.</summary>
    internal bool Serves(FieldAddress address, ExampleValue value) => choice.Keys.Serves(address, value);

    /// <summary>Takes every path parameter value the trial took.</summary>
    internal void Adopt(ValueChain trial) => choice.Keys.Adopt(trial.choice.Keys);

    /// <summary>The value a technique set on a field, taken when it is a path parameter.</summary>
    internal void Take(ValueField field, ExampleValue value)
    {
        if (field.IsPathParameter())
        {
            choice.Keys.Take(field, value);
        }
    }

    /// <summary>
    /// The first value a source gives the field; for a path parameter, the first value its operation's examples did
    /// not take yet: the resolved one, then the sources' other values, then a numbered one, then one drawn again when nothing
    /// else tells the example apart; else the one they share.
    /// </summary>
    internal ResolvedValue? Resolve(ValueField field)
    {
        var first = sources.Select(source => source.ValueOf(field)).FirstOrDefault(value => value is not null);
        return field.IsPathParameter() ? choice.Of(field, first, sources) : first;
    }
}
