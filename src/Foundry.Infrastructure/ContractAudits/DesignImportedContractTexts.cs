using Foundry.Application.Design.Published;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Contract governance's port <see cref="IImportedContractTexts"/> answered by Test design's published query
/// <see cref="IDesignImportedContractTexts"/> (§11 Isolation): the text of an imported contract, translated from its plain
/// record (<see cref="PublishedImportedContractText"/>) into Contract governance's own <see cref="ContractText"/>. The refusals
/// of Microcks are translated into Contract governance's own exceptions.
/// </summary>
internal sealed class DesignImportedContractTexts(IDesignImportedContractTexts texts) : IImportedContractTexts
{
    public async ValueTask<ContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        try
        {
            return await texts.TextOfAsync(api, cancellationToken) is { } published ? new ContractText(published.Artifact, published.Content) : null;
        }
        catch (MicrocksUnavailableException unavailable)
        {
            throw new ImportedContractsUnavailableException(unavailable);
        }
        catch (ContractNotSupportedException unsupported)
        {
            throw new ImportedContractNotSupportedException(unsupported);
        }
    }
}
