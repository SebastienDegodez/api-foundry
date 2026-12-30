using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>What the examples of one operation are designed with: its key and the value resolution of the generation (E1.8).</summary>
internal sealed record ExampleContext(OperationKey Operation, ValueResolution Resolution)
{
    /// <summary>
    /// The example <paramref name="design"/> makes with fresh values, traced on their own; made again with path parameters of
    /// its own when an earlier example of the operation sends the same request, so that the mock tells them apart (PRD §5).
    /// Each identifier the team gives that still names the resource of another example is noted <c>SharedIdentifier</c>.
    /// </summary>
    internal Example? Designed(Func<ExampleValues, Example?> design) => Sent(design)?.Example;

    /// <summary>
    /// The same example, for a technique that varies one value; none when an earlier example of the operation still sends the
    /// same request: the mock would never serve it.
    /// </summary>
    internal Example? DesignedApart(Func<ExampleValues, Example?> design) =>
        Sent(design) is { Distinct: true } sent ? sent.Example : null;

    /// <summary>The example, its request kept, and whether no earlier example of the operation sends the same one; none past the budget of the generation.</summary>
    private (Example Example, bool Distinct)? Sent(Func<ExampleValues, Example?> design)
    {
        if (Resolution.Budget().HasRefused() || design(new ExampleValues(Operation, Resolution)) is not { } example || !Resolution.Budget().Takes(example.Exchange()))
        {
            return null;
        }

        if (Resolution.Send(Operation, example.Request()))
        {
            return (Noted(example, distinct: true), true);
        }

        var alone = design(new ExampleValues(Operation, Resolution.Alone())) ?? example;
        var distinct = Resolution.Send(Operation, alone.Request());
        return (Noted(alone, distinct), distinct);
    }

    private Example Noted(Example example, bool distinct) =>
        example.Values().Values
            .Where(trace => IsShared(new FieldAddress(Operation, trace.Path), trace, distinct))
            .Aggregate(example, (noted, trace) => noted.Noted(new ValueNote(trace.Path, ValueNote.SharedIdentifier)));

    private bool IsShared(FieldAddress address, ValueTrace trace, bool distinct) =>
        trace.Origin().IsGivenByTheTeam() && address.IsPathParameter() && (!distinct || Resolution.Serves(address, trace.Value()));
}
