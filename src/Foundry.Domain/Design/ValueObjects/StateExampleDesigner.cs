namespace Foundry.Domain.Design;

/// <summary>
/// Designs the examples of the technique <c>state-transitions</c> (E3.5, §8 <c>state.transitions v1</c>): for an
/// operation that reads a resource, one example per state its success body enumerates (<see cref="ContractOperation"/>).
/// Any other operation gets no example and no coverage gap: the technique designs states, not the values of a field.
/// </summary>
public sealed record StateExampleDesigner : IExampleTechnique
{
    private static readonly ExampleLabel Label = ExampleLabel.Of(Technique.StateTransitions);

    public ExampleDesign Design(ContractOperation operation, ValueResolution resolution) =>
        ExampleDesign.Of([.. operation.StateExamples(Label, resolution)]);
}
