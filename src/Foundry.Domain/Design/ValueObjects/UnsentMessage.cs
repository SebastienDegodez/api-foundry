namespace Foundry.Domain.Design;

/// <summary>A message no example is designed for, reported with its reason: the mock would not send one, or its content is not told as JSON Schema by the contract.</summary>
public sealed record UnsentMessage(MessageKey Key, GapReason Reason) : IEventMessage
{
    public IEnumerable<string> FieldNames() => [];

    public ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques) =>
        new(new ExampleSet([]), [new CoverageGap(Key.Operation, Key.Field(string.Empty), ExampleLabel.Of(Technique.Nominal), Reason)], []);
}
