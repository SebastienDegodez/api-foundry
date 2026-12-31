namespace Foundry.Domain.Design;

/// <summary>
/// Designs one <c>nominal</c> example per operation of a REST contract (E1.2). Pure and deterministic: no clock,
/// randomness or I/O. The response is the operation's first declared success response; each value follows the value
/// resolution of PRD §9 and keeps its origin (E1.8). An operation without a success response gets no example.
/// </summary>
public sealed record NominalExampleDesigner : IExampleTechnique
{
    public ExampleLabel Label => ExampleLabel.Of(Technique.Nominal);

    public ExampleDesign Design(ContractOperation operation, ValueResolution resolution) =>
        ExampleDesign.Of([.. new[] { operation.NominalExample(resolution) }.OfType<Example>()]);
}
