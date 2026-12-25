using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>What the writing of the mocks of the partners reads beside what their views do (FR-604).</summary>
public interface IPartnerMockProjectionSources : IPartnerContentSources, IPartnerMockContracts
{
    /// <summary>Whether a sandbox repository is declared: without one, no mock is written.</summary>
    Task<bool> HasSandboxAsync(CancellationToken cancellationToken);

    /// <summary>The text of the contract of this version of the API, kept beside its operations; none when none was kept.</summary>
    Task<string?> ContractTextOfAsync(ApiIdentity api, CancellationToken cancellationToken);

    /// <summary>What changes as soon as the operations or the contract kept for any API do, read without reading any of them.</summary>
    Task<string> ContractsRevisionAsync(CancellationToken cancellationToken);
}
