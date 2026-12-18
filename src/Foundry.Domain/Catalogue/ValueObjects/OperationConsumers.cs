using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The services seen calling each operation of the version in force of an API, by its key (FR-303).</summary>
public sealed class OperationConsumers
{
    private readonly IReadOnlyDictionary<OperationKey, CallingServices> consumers;

    private OperationConsumers(IReadOnlyDictionary<OperationKey, CallingServices> consumers)
    {
        this.consumers = consumers;
    }

    public static OperationConsumers None { get; } = new(new Dictionary<OperationKey, CallingServices>());

    public static OperationConsumers Of(IEnumerable<KeyValuePair<OperationKey, CallingServices>> consumers) =>
        new(consumers.ToDictionary(consumer => consumer.Key, consumer => consumer.Value));

    /// <summary>The services seen calling this operation; none when nobody called it.</summary>
    public CallingServices CallersOf(OperationKey operation) => consumers.GetValueOrDefault(operation) ?? CallingServices.None;
}
