namespace Foundry.Domain.Design;

/// <summary>One message of an operation of events: designed from, or left without example for a reason the report gives.</summary>
public interface IEventMessage
{
    MessageKey Key { get; }

    /// <summary>The names of the fields it declares, at any depth.</summary>
    IEnumerable<string> FieldNames();

    /// <summary>What the techniques design for it, or why it has none.</summary>
    ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques);
}
