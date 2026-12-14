using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design.Published;

/// <summary>
/// Published query interface of Test design (EP-001-S03): the text of the contract Microcks holds for an imported API, as a
/// plain record, none when Microcks holds none. Implemented by
/// <see cref="ImportedContractTextsOfDesign"/>.
/// </summary>
public interface IDesignImportedContractTexts
{
    /// <summary>Refused with <c>MicrocksUnavailableException</c> when Microcks does not answer.</summary>
    ValueTask<PublishedImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken);
}
