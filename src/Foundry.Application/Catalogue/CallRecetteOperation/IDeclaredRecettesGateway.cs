using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Port of <see cref="CallRecetteOperationUseCase"/>: the recette address the owner team of an API declared in the catalogue of the Foundry instance, read with the identity of the person (FR-502).</summary>
public interface IDeclaredRecettesGateway
{
    /// <summary>The address in force; none when the team declared none, or when what is served is no address a secret may be sent to.</summary>
    Task<RecetteAddress?> AddressOfAsync(ApiName api, CancellationToken cancellationToken);
}
