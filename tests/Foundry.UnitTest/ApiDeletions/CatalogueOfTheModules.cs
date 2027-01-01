using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ClientGeneration.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Ai;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.DomainEvents;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Microcks;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.TeamContext;
using Foundry.Infrastructure.Traffic;
using Foundry.UnitTest.ApiChanges;
using Foundry.UnitTest.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reqnroll;

namespace Foundry.UnitTest.ApiDeletions;

/// <summary>
/// The catalogue as the modules of the host compose it, over the real files in a temporary directory, so that a test also fails when what
/// Foundry keeps is read without the rule of the deletions (A2.9). Microcks and GitHub alone are doubles, which hold the versions the test imports
/// and one repository of paiements, given as the SDK of the APIs it names; a pass of the catalogue is the real one. The rule on what is read in
/// Microcks is therefore put here by hand: that the modules put it is a test of the integration project, <c>DeletedApiWiringTest</c>.
/// </summary>
internal sealed class CatalogueOfTheModules : IDisposable, IMicrocksContractsGateway, IMicrocksServicesGateway, IPartnerCompaniesGateway, IPipelineRepositories, IGivenSdkRepositories
{
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-api-deletions-").FullName;
    private readonly Dictionary<string, ImportedApi> imported = [];
    private readonly Dictionary<ApiIdentity, ContractDocument> contracts = [];

    private bool silent;

    internal CatalogueOfTheModules(IUserAuthorization reader, string teamBindings = "paiements=acme/paiements-api", Action<IServiceCollection>? doubles = null)
    {
        // Without it, the names of the team spaces cannot be read, and no text nor mock is written for a partner.
        Directory.CreateDirectory(Path.Combine(directory, "teams"));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:team-spaces:directory"] = Path.Combine(directory, "teams"),
            ["foundry:state:directory"] = Path.Combine(directory, "state"),
            ["foundry:decisions:directory"] = directory,
            ["foundry:microcks:console-url"] = "https://microcks.example",
            ["foundry:github:team-bindings"] = teamBindings,
        }).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration).AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IUserAuthorization>(reader).AddSingleton<IPartnerCompaniesGateway>(this);
        services.AddSingleton<IMicrocksContractsGateway>(host => new ContractsWithoutDeleted(this, host.GetRequiredService<IDeletedApis>()));
        services.AddSingleton<IPipelineRepositories>(this).AddSingleton<IGivenSdkRepositories>(this);
        services.AddTrafficModule(configuration);
        services.AddDesignModule(configuration);
        services.AddDomainEventsModule();
        services.AddProposalModule(configuration);
        services.AddContractAuditsModule(configuration);
        services.AddAiModule(configuration);
        services.AddAiUseCases();
        services.AddTeamSpaceModule(configuration);
        services.AddCatalogueModule(configuration);
        services.AddAccessModule(configuration);
        // Registered last, so that the doubles of one test win over the adapters of the modules.
        doubles?.Invoke(services);
        Provider = services.BuildServiceProvider();
    }

    internal PassTime Clock { get; } = new() { Now = new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero) };

    internal Dictionary<string, PartnerCompany> Companies { get; } = [];

    /// <summary>The APIs whose SDK the repository of paiements holds.</summary>
    internal List<string> Sdks { get; } = [];

    /// <summary>What GitHub was asked about.</summary>
    internal List<string> AskedOfGitHub { get; } = [];

    internal ServiceProvider Provider { get; }

    internal string TeamSpaces => Path.Combine(directory, "teams");

    internal string DeletionJournal => Path.Combine(directory, ".catalogue", "api-deletions.jsonl");

    public void Dispose()
    {
        Provider.Dispose();
        Directory.Delete(directory, recursive: true);
    }

    internal T Port<T>() where T : notnull => Provider.GetRequiredService<T>();

    internal void Holds(string api, string version, string repository) =>
        imported[api] = new ImportedApi(ApiIdentity.Of(api, version), [new RepositoryName(Forge.GitHub, repository)], []) { ImportedAt = Clock.Now };

    internal void HoldsRest(string api, string version, string repository, ContractDocument contract) =>
        HoldsOf(ImportedApiProtocol.Rest, api, version, repository, contract);

    internal void HoldsEvents(string api, string version, string repository, ContractDocument contract) =>
        HoldsOf(ImportedApiProtocol.Events, api, version, repository, contract);

    internal void HoldsGraphQl(string api, string version, string repository, ContractDocument contract) =>
        HoldsOf(ImportedApiProtocol.GraphQl, api, version, repository, contract);

    internal void HoldsGrpc(string api, string version, string repository, ContractDocument contract) =>
        HoldsOf(ImportedApiProtocol.Grpc, api, version, repository, contract);

    private void HoldsOf(ImportedApiProtocol protocol, string api, string version, string repository, ContractDocument contract)
    {
        Holds(api, version, repository);
        imported[api] = imported[api] with { Protocol = protocol };
        contracts[ApiIdentity.Of(api, version)] = contract;
    }

    /// <summary>The labels of the Microcks metadata of this API it holds.</summary>
    internal void Labels(string api, params string[] labels) =>
        imported[api] = new ImportedApi(imported[api].Api, imported[api].Repositories, labels) { ImportedAt = imported[api].ImportedAt, Protocol = imported[api].Protocol };

    internal void Loses(string api) => imported.Remove(api);

    /// <summary>Microcks no longer answers: nothing is read there any more.</summary>
    internal void FallsSilent() => silent = true;

    private Dictionary<string, ImportedApi> Answered() => silent ? throw new MicrocksUnavailableException() : imported;

    internal async Task ReadsMicrocksAsync(int times)
    {
        for (var time = 0; time < times; time++)
        {
            await Port<ProjectCatalogueUseCase>().HandleAsync(new ProjectCatalogueCommand(PassId.New()), Token);
            await Port<ProjectApiOperationsUseCase>().HandleAsync(new ProjectApiOperationsCommand(PassId.New()), Token);
        }
    }

    ValueTask<IReadOnlyList<ImportedApi>> IMicrocksContractsGateway.ImportedApisAsync(CancellationToken cancellationToken) =>
        new([.. Answered().Values.Where(api => api.Protocol == ImportedApiProtocol.Rest)]);

    ValueTask<ContractDocument?> IMicrocksContractsGateway.ExampleContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        contracts.TryGetValue(api, out var contract) ? new(contract) : ((IMicrocksContractsGateway)this).ContractOfAsync(api, cancellationToken);

    ValueTask<IReadOnlyList<ImportedApi>> IMicrocksContractsGateway.ServedApisAsync(CancellationToken cancellationToken) => new([.. Answered().Values]);

    ValueTask<ContractDocument?> IMicrocksContractsGateway.ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        new(contracts.GetValueOrDefault(api) ?? new ContractDocument("openapi.yaml", $$"""
        openapi: 3.0.3
        info: { title: {{api.Name.Value}}, version: {{api.Version.Value}} }
        paths:
          /soldes: { get: { operationId: solde.lire, responses: { '200': { description: ok } } } }
          /clients: { get: { operationId: client.lire, responses: { '200': { description: ok } } } }
        """));

    Task<PartnerCompanies> IPartnerCompaniesGateway.ReadAsync(CancellationToken cancellationToken) => new PartnersOf([.. Companies.Values]).ReadAsync(cancellationToken);

    ValueTask<MicrocksService?> IMicrocksServicesGateway.ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        new(Answered().ContainsKey(api.Name.Value) ? new MicrocksService(api.Name.Value, new Uri("https://microcks.example/#/tests/create")) : null);

    Task<ForgeRepository?> IPipelineRepositories.FindAsync(RepositoryName repository, CancellationToken cancellationToken)
    {
        AskedOfGitHub.Add(repository.Value);
        return Task.FromResult<ForgeRepository?>(new ForgeRepository(new ForgeRepositoryId("101", "7"), new DefaultBranch(repository, "main")));
    }

    Task<IReadOnlyList<GivenSdkRepository>> IGivenSdkRepositories.ReadAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<GivenSdkRepository>>(
        [.. Sdks.Select(api => new GivenSdkRepository(new ApiName(api), new RepositoryName(Forge.GitHub, "acme/paiements-sdk"), "Nadia", Clock.Now))]);

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
