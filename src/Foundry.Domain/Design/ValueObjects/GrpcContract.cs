using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The design's own model of a gRPC service (E1.11): the API it is and its methods. Of the techniques, only the nominal one and the one of
/// the values of an enumeration suit it: a <c>.proto</c> file writes no bound, no error answer and no state.
/// </summary>
public sealed record GrpcContract(ApiIdentity Api, ValueList<IGrpcMethod> Methods) : IExampleContract
{
    private static readonly Technique[] Suited = [Technique.Nominal, Technique.EquivalencePartitions];

    public ContractKind Kind => ContractKind.Grpc;

    public IReadOnlyList<OperationKey> OperationKeys() => [.. Methods.Select(method => method.Key)];

    public IEnumerable<string> FieldNames() => Methods.SelectMany(method => method.FieldNames());

    /// <summary>None: a <c>.proto</c> file declares no status.</summary>
    public ValueList<string> DeclaredStatuses(OperationKey key) => [];

    /// <summary>Every technique that suits it when none is selected; refused with <see cref="TechniqueNotForGrpcException"/>.</summary>
    public IReadOnlyList<Technique> Selected(IReadOnlyList<Technique> asked)
    {
        if (asked.FirstOrDefault(technique => !Suited.Contains(technique)) is { } unsuited)
        {
            throw new TechniqueNotForGrpcException(unsuited.Text);
        }

        return asked.Count == 0 ? Suited : asked;
    }

    public ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques) => ExampleDesign.Joined(Methods.Select(method => method.Design(techniques)));

    public DispatchPlan Dispatchers(ExampleSet examples, ApiMetadataFolder folder) =>
        DispatchPlan.OfMethods(Methods.OfType<GrpcMethod>().Select(method => method.Operation), examples, folder);
}
