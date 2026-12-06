namespace Foundry.Domain.Design;

/// <summary>What an example exchanges, with its values' origins and the notes on them (E1.8).</summary>
public sealed record TracedExchange(ExampleExchange Exchange, ValueTraces Values)
{
    internal ExampleRequest Request() => Exchange.Request;

    internal ExampleResponse Response() => Exchange.Response;

    /// <summary>Whether the contract accepts every value of the exchange (E1.3).</summary>
    internal bool IsValid() => Values.Notes.All(note => ValueNote.OutsideContract != note.Reason);
}
