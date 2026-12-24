using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>Port (EP-007): journals the contracts Foundry imports for the SDK repositories; one of an identifier already kept is not kept again, and none is rewritten.</summary>
public interface ISdkContractImportJournalGateway : ISdkContractImportsGateway
{
    Task RecordAsync(SdkContractImportId id, SdkContractImported imported, CancellationToken cancellationToken);
}
