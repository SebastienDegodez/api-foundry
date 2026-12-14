using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The calls of an operation a named service made: its name, never a value of the calls (FR-303, NFR-02).</summary>
public sealed record CountedCaller(OperationKey Operation, CallerName Caller) : ICountedTraffic
{
    public void RecordTo(ITrafficCountsRecording recording, CallCount calls) => recording.Caller(Operation, Caller, calls);
}
