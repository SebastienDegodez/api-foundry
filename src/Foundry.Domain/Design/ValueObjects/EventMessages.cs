using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The messages of an API of events, in contract order: at least one.</summary>
public sealed class EventMessages
{
    private readonly IReadOnlyList<IEventMessage> messages;

    public EventMessages(IReadOnlyList<IEventMessage> messages)
    {
        if (messages.Count == 0)
        {
            throw new ContractWithoutOperationException();
        }

        this.messages = [.. messages];
    }

    internal IReadOnlyList<OperationKey> Operations() => [.. messages.Select(message => message.Key.Operation).Distinct()];

    internal IEnumerable<string> FieldNames() => messages.SelectMany(message => message.FieldNames());

    /// <summary>What is designed for each message, in contract order; of two examples a contract makes share a name, the first.</summary>
    internal ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques)
    {
        var designs = messages.Select(message => message.Design(techniques)).ToList();
        return new ExampleDesign(
            new ExampleSet([.. designs.SelectMany(design => design.Examples.Stream()).DistinctBy(example => example.Key())]),
            [.. designs.SelectMany(design => design.Gaps())],
            []);
    }
}
