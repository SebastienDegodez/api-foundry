using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port: the text of the AsyncAPI contract of an Events API, as Microcks holds it, read when a person downloads it.</summary>
public interface IEventContractTextsGateway
{
    /// <summary>None when Microcks holds none. Refused with <see cref="CatalogueContractUnavailableException"/> when Microcks does not answer.</summary>
    ValueTask<ImportedContractText?> EventContractOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
