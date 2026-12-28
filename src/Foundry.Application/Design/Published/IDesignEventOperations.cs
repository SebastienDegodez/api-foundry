using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (EP-001-S24): the operations Microcks serves for an Events API, each named by
/// its direction then its channel (<c>SUBSCRIBE orders/created</c>); none when Microcks holds no such API. Implemented by
/// <see cref="EventOperationsOfDesign"/>.
/// </summary>
public interface IDesignEventOperations
{
    /// <summary>Refused with <c>MicrocksUnavailableException</c> when Microcks does not answer.</summary>
    ValueTask<IReadOnlyList<string>> OperationsOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
