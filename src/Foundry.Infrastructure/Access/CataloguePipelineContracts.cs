using Foundry.Application.Access;
using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The port <see cref="IPipelineContracts"/> of the trusted pipelines (EP-007) answered by the catalogue's published query <see cref="IOwnedContracts"/>:
/// the contract in force as the team space reads it, its only server the mock of the API. Its refusals are told as those of this context.
/// </summary>
internal sealed class CataloguePipelineContracts(IOwnedContracts contracts) : IPipelineContracts
{
    public async Task<PipelineContract> InForceAsync(ApiName api, TeamSpaceId space, CancellationToken cancellationToken)
    {
        try
        {
            var contract = await contracts.ContractInForceAsync(api, [space], cancellationToken).ConfigureAwait(false);
            return new PipelineContract(contract.Api.Version, contract.Content);
        }
        catch (NoContractInForceException)
        {
            throw new PipelineContractNotInForceException(api);
        }
        catch (ContractInForceUnreadableException)
        {
            throw new PipelineContractUnreadableException(api);
        }
    }
}
