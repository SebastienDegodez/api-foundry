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

    public Task<IReadOnlyDictionary<ApiIdentity, AgentCardPlace>> PlacesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<ApiIdentity, AgentCardPlace>>(bound.Keys.ToDictionary(
            api => api, api => new AgentCardPlace(new RepositoryFolder(new RepositoryName(Forge.GitHub, Owner + api.Name.Value), "apis/claims", "main"), new AgentCardName("openapi.yaml", Shared))));

    public Task<IReadOnlyList<RepositoryFile>> FilesInAsync(RepositoryFolder folder, CancellationToken cancellationToken) => Task.FromResult(In(folder).Files());

    public Task<RepositoryText?> TextOfAsync(RepositoryFolder folder, RepositoryFile file, CancellationToken cancellationToken) => Task.FromResult(In(folder).Read(file.Name));

    private GuideRepository In(RepositoryFolder folder) => Of(folder.Repository.Value[Owner.Length..]);
}
