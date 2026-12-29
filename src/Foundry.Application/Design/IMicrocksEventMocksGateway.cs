using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Gateway: « Which examples does Microcks hold of the messages of this Events API, and does it send them? » (FR-104, FR-105). Reads only;
/// none when Microcks holds no such Events API. Refuses with <c>MicrocksUnavailableException</c> when Microcks does not answer.
/// </summary>
public interface IMicrocksEventMocksGateway
{
    ValueTask<EventMocks?> MocksOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
