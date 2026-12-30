using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The design's own model of an AsyncAPI contract (E1.11): the API it describes and its messages. Of the techniques, only those
/// that vary what is sent suit it: nothing answers a message, so it has neither error response nor state to read, and a message
/// the contract refuses is never designed, as the mock would send it to every consumer.
/// </summary>
public sealed record EventContract(ApiIdentity Api, EventMessages Messages) : IExampleContract
{
    /// <summary>The techniques that suit a message, in the order of the catalogue.</summary>
    private static readonly Technique[] Suited = [Technique.Nominal, Technique.BoundaryValues, Technique.EquivalencePartitions];

    public ContractKind Kind => ContractKind.Events;

    public IReadOnlyList<OperationKey> OperationKeys() => Messages.Operations();

    public IEnumerable<string> FieldNames() => Messages.FieldNames();

    /// <summary>None: nothing answers a message.</summary>
    public ValueList<string> DeclaredStatuses(OperationKey key) => [];

    /// <summary>The nominal message and those at the bounds when none is selected; refused with <see cref="TechniqueNotForEventsException"/>.</summary>
    public IReadOnlyList<Technique> Selected(IReadOnlyList<Technique> asked)
    {
        if (asked.FirstOrDefault(technique => !Suited.Contains(technique)) is { } unsuited)
        {
            throw new TechniqueNotForEventsException(unsuited.Text);
        }

        return asked.Count == 0 ? [Technique.Nominal, Technique.BoundaryValues] : asked;
    }

    public ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques) => Messages.Design(techniques);

    /// <summary>None: Microcks sends every message, it chooses none.</summary>
    public DispatchPlan Dispatchers(ExampleSet examples, ApiMetadataFolder folder) => new([], folder);
}
