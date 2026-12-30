using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The implementation of <see cref="IDesignEventMocks"/>: the mock Microcks tells of an Events API, read through
/// <see cref="IMicrocksEventMocksGateway"/>. No entry point: the catalogue's adapter calls it through the interface, the composition root
/// registers it.
/// </summary>
public sealed class EventMocksOfDesign(IMicrocksEventMocksGateway microcks) : IDesignEventMocks
{
    public ValueTask<EventMocks?> MocksOfAsync(ApiIdentity api, CancellationToken cancellationToken) => microcks.MocksOfAsync(api, cancellationToken);
}
