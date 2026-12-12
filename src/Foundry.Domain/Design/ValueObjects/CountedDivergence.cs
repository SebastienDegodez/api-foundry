using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The calls of one divergence of the operation: where it is and the rule of <c>diff.classifier v1</c> that found it (FR-102).</summary>
public sealed record CountedDivergence(OperationKey Operation, DivergenceKey Divergence) : ICountedTraffic
{
    public void RecordTo(ITrafficCountsRecording recording, CallCount calls) => recording.Divergence(Operation, Divergence, calls);
}
