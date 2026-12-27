using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// How an example chooses its path parameters among the values its operation's examples took (<paramref name="Keys"/>, PRD
/// §5): <paramref name="Alone"/> when nothing but its path tells it apart, so that a parameter whose schema accepts no number
/// takes a value drawn again rather than the one the others share.
/// </summary>
internal sealed record PathParameterChoice(DispatchKeys Keys, bool Alone)
{
    internal static PathParameterChoice New() => new(new DispatchKeys(), false);

    /// <summary>The same choice on a copy of the values taken: a trial design.</summary>
    internal PathParameterChoice Trial() => this with { Keys = Keys.Copy() };

    /// <summary>
    /// The first value no example of the operation took: the one resolved, then the sources' other values, then a numbered one,
    /// then one drawn again; else the one they share.
    /// </summary>
    internal ResolvedValue? Of(ValueField field, ResolvedValue? resolved, IReadOnlyList<IValueSource> sources) =>
        Keys.Claim(field, resolved, sources.SelectMany(source => source.AlternativesOf(field)))
            ?? Keys.DrawnAgain(field, resolved, sources.SelectMany(source => source.DrawnAgain(field)), Alone);
}
