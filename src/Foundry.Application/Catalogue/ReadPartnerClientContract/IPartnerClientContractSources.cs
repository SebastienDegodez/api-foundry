namespace Foundry.Application.Catalogue;

/// <summary>What the contract of a partner company is read from (EP-006-S10): the view of the company, its mocks, both written by the pass, and the journal that tells whether they are still up to date.</summary>
public interface IPartnerClientContractSources : IKeptPartnerCataloguesGateway, IKeptPartnerMocksGateway, IKeptPartnerDecisionsGateway;
