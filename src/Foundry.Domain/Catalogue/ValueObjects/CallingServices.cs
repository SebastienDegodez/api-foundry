using System.Collections;

namespace Foundry.Domain.Catalogue;

/// <summary>The services seen calling an operation, by name, in their order, first-class collection (FR-303).</summary>
public sealed class CallingServices : IEnumerable<ServiceName>
{
    private readonly IReadOnlyList<ServiceName> services;

    private CallingServices(IEnumerable<ServiceName> services)
    {
        this.services = [.. services];
    }

    public static CallingServices None { get; } = new([]);

    public static CallingServices Of(IEnumerable<ServiceName> services) => new(services);

    public IEnumerator<ServiceName> GetEnumerator() => services.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
