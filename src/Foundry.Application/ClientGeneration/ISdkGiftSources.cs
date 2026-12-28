using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>Port of <see cref="GiveSdkRepositoryUseCase"/> (EP-007), read only: the languages the instance offers, and whether the pipeline of a repository already given was revoked.</summary>
public interface ISdkGiftSources : ISdkPipelineRevocations
{
    OfferedLanguages Offered();
}
