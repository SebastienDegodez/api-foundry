namespace Foundry.Domain.Design;

/// <summary>
/// One class of observed calls (E2.16): the example its first call gives, and the tally of the calls it stands for and of
/// how their fields varied.
/// </summary>
public sealed record ObservedCase
{
    private readonly FirstCall first;

    internal ObservedCase(FirstCall first, CaseTally tally)
    {
        this.first = first;
        Tally = tally;
    }

    public Example First => first.Example;

    internal CaseTally Tally { get; }

    /// <summary>
    /// Its candidate example: the first call, each response field that changed at every call within one form written as a
    /// Microcks expression (E2.14), every value traced: copied from the call (<c>traffic</c>), masked and left to complete
    /// (<c>traffic masked</c>), or as resolved or rewritten (E2.3, E2.15).
    /// </summary>
    public Example Candidate() => first.Told(Tally.Variations.Observed(Tally.Variations.Stabilized(First)));

    /// <summary>What the mock finds its example by when it is a call of GraphQL; none for a call of REST.</summary>
    internal ComparedArguments? Arguments() => first.Sent is null ? null : ComparedArguments.Of(First.Operation(), First.Request().Body!);

    /// <summary>How many calls it stands for.</summary>
    public CallCount Calls() => Tally.Calls;

    internal ObservedCase Counted(FieldReadings readings) => new(first, Tally.Counted(readings));

    public bool HoldsMaskedValue() => Tally.Variations.HoldsMaskedValue();

    /// <summary>
    /// Whether its first call, as received, shows in clear a value that may be personal data or a secret
    /// (<see cref="ClearValues"/>, NFR-02).
    /// </summary>
    public bool ShowsValueInClear() => ClearValues.ShownIn(First);

    /// <summary>The same class whose masked body values take the value the resolution gives them, or are noted to complete (E2.15).</summary>
    internal ObservedCase Unmasked(ValueResolution? resolution) => new(first with { Example = Tally.Variations.Unmasked(First, resolution) }, Tally);
}
