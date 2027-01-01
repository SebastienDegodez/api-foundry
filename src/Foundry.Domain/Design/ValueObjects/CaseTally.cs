namespace Foundry.Domain.Design;

/// <summary>The calls of one class (E2.16) and how each field its contract declares varied across them (E2.14, E2.15).</summary>
internal sealed record CaseTally(CallCount Calls, FieldVariations Variations)
{
    /// <summary>The tally of a class after its first call.</summary>
    internal static CaseTally First(FieldReadings readings) => new(CallCount.One(), FieldVariations.Of(readings));

    /// <summary>The tally once one more call of the class gave these values.</summary>
    internal CaseTally Counted(FieldReadings readings) => new(Calls.PlusOne(), Variations.Next(readings));

    /// <summary>The same tally told from that call, already counted: the example of the class is of its values.</summary>
    internal CaseTally From(FieldReadings readings) => this with { Variations = Variations.From(readings) };
}
