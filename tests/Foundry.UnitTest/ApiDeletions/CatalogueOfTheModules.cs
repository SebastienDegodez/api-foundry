using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.DomainEvents;
using Foundry.Infrastructure.Messages;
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
/// The catalogue as the modules of the host compose it, over the real files in a temporary directory, so that a test also fails when a
/// reading is wired without the rule of the deletions (A2.9). Microcks alone is a double, which holds the versions the test imports; a pass
/// of the catalogue is the real one.
/// </summary>
internal sealed class CatalogueOfTheModules : IDisposable, IMicrocksContractsGateway, IMicrocksServicesGateway, IPartnerCompaniesGateway
{
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-api-deletions-").FullName;
    private readonly Dictionary<string, ImportedApi> imported = [];

    internal CatalogueOfTheModules(IUserAuthorization reader)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["foundry:team-spaces:directory"] = Path.Combine(directory, "teams"),
            ["foundry:state:directory"] = Path.Combine(directory, "state"),
            ["foundry:decisions:directory"] = directory,
            ["foundry:github:team-bindings"] = "paiements=acme/paiements-api",
        }).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration).AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IUserAuthorization>(reader).AddSingleton<IPartnerCompaniesGateway>(this);
        services.AddSingleton<IMicrocksContractsGateway>(host => new ContractsWithoutDeleted(this, host.GetRequiredService<IDeletedApis>()));
        services.AddTrafficModule(configuration);
        services.AddDesignModule(configuration);
        services.AddDomainEventsModule();
        services.AddProposalModule(configuration);
        services.AddContractAuditsModule(configuration);
        services.AddAiModule(configuration);
        services.AddAiUseCases();
        services.AddTeamSpaceModule(configuration);
        services.AddCatalogueModule(configuration);
        Provider = services.BuildServiceProvider();
    }

    internal PassTime Clock { get; } = new() { Now = new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero) };

    internal Dictionary<string, PartnerCompany> Companies { get; } = [];

    internal ServiceProvider Provider { get; }

    internal string DeletionJournal => Path.Combine(directory, ".catalogue", "api-deletions.jsonl");

    public void Dispose()
    {
        Provider.Dispose();
        Directory.Delete(directory, recursive: true);
    }

    internal T Port<T>() where T : notnull => Provider.GetRequiredService<T>();

    internal void Holds(string api, string version, string repository) =>
        imported[api] = new ImportedApi(ApiIdentity.Of(api, version), [new RepositoryName(Forge.GitHub, repository)], []) { ImportedAt = Clock.Now };

    internal void Loses(string api) => imported.Remove(api);

    internal async Task ReadsMicrocksAsync(int times)
    {
        for (var time = 0; time < times; time++)
        {
            await Port<ProjectCatalogueUseCase>().HandleAsync(new ProjectCatalogueCommand(PassId.New()), Token);
            await Port<ProjectApiOperationsUseCase>().HandleAsync(new ProjectApiOperationsCommand(PassId.New()), Token);
        }
    }

    ValueTask<IReadOnlyList<ImportedApi>> IMicrocksContractsGateway.ImportedApisAsync(CancellationToken cancellationToken) => new([.. imported.Values]);

    ValueTask<IReadOnlyList<ImportedApi>> IMicrocksContractsGateway.ServedApisAsync(CancellationToken cancellationToken) => new([.. imported.Values]);

    ValueTask<ContractDocument?> IMicrocksContractsGateway.ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) => new(new ContractDocument("openapi.yaml", $$"""
        openapi: 3.0.3
        info: { title: {{api.Name.Value}}, version: {{api.Version.Value}} }
        paths:
          /soldes: { get: { operationId: solde.lire, responses: { '200': { description: ok } } } }
          /clients: { get: { operationId: client.lire, responses: { '200': { description: ok } } } }
        """));

    Task<PartnerCompanies> IPartnerCompaniesGateway.ReadAsync(CancellationToken cancellationToken) => new PartnersOf([.. Companies.Values]).ReadAsync(cancellationToken);

    ValueTask<MicrocksService?> IMicrocksServicesGateway.ServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        new(new MicrocksService(api.Name.Value, new Uri("https://microcks.example/#/tests/create")));

    private static CancellationToken Token => TestContext.Current.CancellationToken;
}
