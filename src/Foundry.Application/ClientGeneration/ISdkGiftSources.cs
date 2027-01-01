using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>Port of <see cref="GiveSdkRepositoryUseCase"/> (EP-007), read only: the languages the instance offers, whether the catalogue holds the API, and whether the pipeline of a repository already given was revoked.</summary>
public interface ISdkGiftSources : ISdkPipelineRevocations
{
    OfferedLanguages Offered();

    /// <summary>Whether the catalogue the last pass kept holds an API with a contract of this name, a private one included; none before the first pass.</summary>
    Task<bool> HasContractAsync(ApiName api, CancellationToken cancellationToken);
}
