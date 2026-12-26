using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>What the contract of a partner company is read from (EP-006-S10): the view of the company, its mocks, both written by the pass, and what tells whether they still hold: the journal of the owner teams, the private APIs, the sandbox repository.</summary>
public interface IPartnerClientContractSources : IKeptPartnerCataloguesGateway, IKeptPartnerMocksGateway, IKeptPartnerDecisionsGateway
{
    /// <summary>The APIs private to their owner team now, which the pass may not have closed yet.</summary>
    Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken);

    /// <summary>Whether a sandbox repository is declared, be its declaration readable or not: without one, no pass writes any contract.</summary>
    Task<bool> HasSandboxAsync(CancellationToken cancellationToken);
}
