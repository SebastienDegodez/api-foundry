namespace Foundry.Domain.Design;

/// <summary>
/// What the traffic counts of an API count (FR-102, FR-103, FR-303, NFR-02): the calls of an operation
/// (<see cref="CountedOperation"/>), the calls a body field it declares appears in (<see cref="CountedField"/>), the
/// calls of one of its divergences (<see cref="CountedDivergence"/>), or the calls a named service made of it
/// (<see cref="CountedCaller"/>). Names only, never a value.
/// </summary>
public interface ICountedTraffic
{
    /// <summary>Tells the recording what it counts and its calls.</summary>
    void RecordTo(ITrafficCountsRecording recording, CallCount calls);
}
