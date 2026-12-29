using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.Guides;

namespace Foundry.UnitTest.AgentCards;

/// <summary>The repositories of the teams in memory: the folder of the contract of each API an importer reads, <c>openapi.yaml</c>, one repository per API.</summary>
internal sealed class AgentCardRepositories : IAgentCardFilesGateway
{
    private const string Owner = "acme/";

    private readonly Dictionary<ApiIdentity, GuideRepository> bound = [];

    /// <summary>Whether another API has its contract in the same folders.</summary>
    public bool Shared { get; set; }

    public void Bind(ApiIdentity api) => bound.Add(api, new GuideRepository());

    public void Unbind(string api) => bound.Remove(bound.Keys.Single(one => one.Name.Value == api));

    public GuideRepository Of(string api) => bound.Single(one => one.Key.Name.Value == api).Value;

    public Task<ILookup<ApiIdentity, AgentCardPlace>> PlacesAsync(CancellationToken cancellationToken) =>
        Task.FromResult(bound.Keys.SelectMany(api => Shared ? [api, ApiIdentity.Of("beside-" + api.Name.Value, "1.0.0")] : new[] { api }, (api, one) => (Api: one, Place: PlaceOf(api)))
            .ToLookup(one => one.Api, one => one.Place));

    public Task<IReadOnlyList<RepositoryFile>> FilesInAsync(RepositoryFolder folder, CancellationToken cancellationToken) => Task.FromResult(In(folder).Files());

    public Task<RepositoryText?> TextOfAsync(RepositoryFolder folder, RepositoryFile file, CancellationToken cancellationToken) => Task.FromResult(In(folder).Read(file.Name));

    private static AgentCardPlace PlaceOf(ApiIdentity api) => new(new RepositoryFolder(new RepositoryName(Forge.GitHub, Owner + api.Name.Value), "apis/claims", "main"), "openapi.yaml");

    private GuideRepository In(RepositoryFolder folder) => Of(folder.Repository.Value[Owner.Length..]);
}
