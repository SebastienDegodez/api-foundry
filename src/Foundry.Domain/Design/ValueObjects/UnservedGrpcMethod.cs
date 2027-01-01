using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>A method of a gRPC service no example is designed for, reported with its reason: it exchanges a stream, or a type the contract read does not hold.</summary>
public sealed record UnservedGrpcMethod(OperationKey Key, GapReason Reason) : IGrpcMethod
{
    public IEnumerable<string> FieldNames() => [];

    public ExampleDesign Design(Func<ContractOperation, ExampleDesign> techniques) =>
        new(new ExampleSet([]), [new CoverageGap(Key, string.Empty, ExampleLabel.Of(Technique.Nominal), Reason)], []);
}
