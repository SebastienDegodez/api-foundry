using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>The calls of an operation each declared body field appears in, in the order first seen (FR-103): never a value.</summary>
internal sealed class FieldPresences
{
    private readonly OrderedDictionary<BodyFieldPlace, CallCount> present = [];

    /// <summary>One more call carrying each of these fields.</summary>
    internal void MarkPresent(IEnumerable<BodyFieldPlace> fields)
    {
        foreach (var field in fields)
        {
            present[field] = present.TryGetValue(field, out var calls) ? calls.PlusOne() : CallCount.One();
        }
    }

    /// <summary>The counts of the fields of that operation: the calls each appears in.</summary>
    internal ApiTrafficCounts Counts(OperationKey operation) =>
        ApiTrafficCounts.Of(present.Select(field => KeyValuePair.Create<ICountedTraffic, CallCount>(new CountedField(operation, field.Key), field.Value)));
}
