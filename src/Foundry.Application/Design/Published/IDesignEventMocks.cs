using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design: what Microcks tells of the mock of an Events API, the examples it holds of each operation and
/// how it sends them; none when Microcks holds no such API. Implemented by <see cref="EventMocksOfDesign"/>.
/// </summary>
public interface IDesignEventMocks
{
    /// <summary>Refused with <c>MicrocksUnavailableException</c> when Microcks does not answer.</summary>
    ValueTask<EventMocks?> MocksOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
