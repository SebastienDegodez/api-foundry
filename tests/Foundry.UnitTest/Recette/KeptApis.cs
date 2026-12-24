using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Recette;

/// <summary>The catalogue a pass kept, in memory: APIs, each of one team, some private to it.</summary>
internal sealed class KeptApis : IKeptCatalogueGateway
{
    private static readonly DateTimeOffset Pass = new(2026, 12, 19, 8, 0, 0, TimeSpan.Zero);

    private readonly List<CatalogueEntry> entries = [];
    private PrivateApis privates = PrivateApis.None;

    public void Hold(ApiName api, string team) => Give(api, ApiOwner.Of([new TeamSpaceId(team)]));

    /// <summary>The API, of this owner from now on.</summary>
    public void Give(ApiName api, ApiOwner owner)
    {
        entries.RemoveAll(entry => entry.Api.Identity.Name == api);
        entries.Add(new CatalogueEntry(new ServedApi(ApiIdentity.Of(api.Value, "2.3.0"), ApiProtocol.Rest), new ApiImport(owner, new ImportDate(null))));
    }

    /// <summary>The API is no longer in the catalogue; once it holds none, no pass ever read it.</summary>
    public void Forget(ApiName api) => entries.RemoveAll(entry => entry.Api.Identity.Name == api);

    public void MakePrivate(ApiName api, string team) => privates = PrivateApis.Of([KeyValuePair.Create(api, VisibilityDecisions.Of([
        new VisibilityDecision(new VisibilityChange(ApiVisibility.Internal, ApiVisibility.Private), new VisibilityTrace(new VisibilityDecider("Inès", new TeamSpaceId(team)), Pass)),
    ]))]);

    public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(entries.Count == 0 ? null : InternalCatalogue.Of(entries, Pass));

    public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(privates);
}

/// <summary>No partner company, and no decision about one.</summary>
internal sealed class NoPartnerDecisions : IPartnerCompaniesGateway, IKeptPartnerDecisionsGateway
{
    Task<PartnerCompanies> IPartnerCompaniesGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult(PartnerCompanies.Of([]));

    Task<PartnerDecisions> IKeptPartnerDecisionsGateway.ReadAsync(CancellationToken cancellationToken) => Task.FromResult(PartnerDecisions.None);

    public Task<PartnerMaskDecisions> ReadMasksAsync(CancellationToken cancellationToken) => Task.FromResult(PartnerMaskDecisions.None);
}
