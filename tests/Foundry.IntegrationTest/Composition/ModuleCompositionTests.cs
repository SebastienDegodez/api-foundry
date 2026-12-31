using Foundry.Infrastructure.Security;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Ai;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.DomainEvents;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.Infrastructure.Traffic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Composition;

/// <summary>
/// The Infrastructure modules (<c>Add…Module</c>) build with only what they document as required. The container is
/// validated at build (every registered service resolvable, no scoped service captured by a singleton), so a port that a
/// module's use case needs and nobody registers fails here, not at the first request.
/// The leaf modules (traffic observation, forges, stores, domain events) build alone, with the user's rights of the host. The modules of the contract cluster
/// (design, proposals, contract audits, team space, and the catalogue that reads them) need one another as their
/// summaries document, so they are composed together in the order of the host.
/// A module that reads a port another module registers registers it too, with <c>TryAdd</c> (the first registration wins):
/// the tests that follow compose the cluster, remove that port, then compose the module again: it must bring the port back.
/// </summary>
public sealed class ModuleCompositionTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-composition-").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private IConfiguration Settings(params (string Key, string Value)[] more) => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["foundry:team-spaces:directory"] = Path.Combine(directory, "teams"),
        ["foundry:state:directory"] = Path.Combine(directory, "state"),
        ["foundry:decisions:directory"] = Path.Combine(directory, "decisions"),
    }.Concat(more.Select(setting => KeyValuePair.Create<string, string?>(setting.Key, setting.Value)))).Build();

    private static ServiceCollection Services(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(configuration);
        // The user's rights, read from the identity of the request the host (Foundry.Api) supplies.
        services.AddUserAuthorizationModule(configuration, _ => new System.Security.Claims.ClaimsPrincipal(), _ => Domain.Catalogue.PartnerCompanies.None, _ => Domain.Access.InstanceRights.Undecided);
        services.AddFormerTeamSpaces(configuration, _ => new System.Security.Claims.ClaimsPrincipal(), _ => Domain.Catalogue.PartnerCompanies.None, _ => Domain.Access.InstanceRights.Undecided);
        return services;
    }

    private static readonly ServiceProviderOptions Validated = new() { ValidateOnBuild = true, ValidateScopes = true };

    private static readonly Dictionary<string, Action<IServiceCollection, IConfiguration>> Modules = new()
    {
        ["TrafficObservation"] = (services, configuration) => services.AddTrafficModule(configuration),
        ["Forges"] = (services, configuration) => services.AddForgesModule(configuration),
        ["Stores"] = (services, configuration) => services.AddStoresModule(configuration),
        ["DomainEvents"] = (services, _) => services.AddDomainEventsModule(),
    };

    public static TheoryData<string> LeafModules() => new(Modules.Keys);

    [Theory]
    [MemberData(nameof(LeafModules))]
    public void A_leaf_module_builds_alone(string module)
    {
        var configuration = Settings();
        var services = Services(configuration);
        Modules[module](services, configuration);

        using var provider = services.BuildServiceProvider(Validated);

        Assert.NotNull(provider);
    }

    /// <summary>The modules of the contract cluster, in the order of <c>HttpApi.AddFoundryHttpApi</c>, with their companions.</summary>
    private static void Cluster(IServiceCollection services, IConfiguration configuration)
    {
        // The logs the host (Foundry.Api) supplies to the modules.
        services.TryAddSingleton<IGapFillingLog, SilentLogs>();
        services.TryAddSingleton<IContractAuditLog, SilentLogs>();
        services.TryAddSingleton<IContractChangeLog, SilentLogs>();
        services.AddTrafficModule(configuration);
        services.AddDesignModule(configuration);
        services.AddDomainEventsModule();
        services.AddProposalModule(configuration);
        services.AddContractAuditsModule(configuration);

        services.AddAiModule(configuration);
        services.AddAiUseCases();
        services.AddTeamSpaceModule(configuration);
    }

    [Fact]
    public void The_contract_cluster_builds_in_the_order_of_the_host()
    {
        var configuration = Settings();
        var services = Services(configuration);
        Cluster(services, configuration);

        using var provider = services.BuildServiceProvider(Validated);

        Assert.NotNull(provider);
    }

    private const string OneOperation = """
        openapi: 3.0.0
        info:
          title: Orders
          version: '1'
        paths:
          /orders:
            get:
              responses:
                '200':
                  description: ok
                  content:
                    application/json:
                      schema:
                        type: object
                        properties:
                          id:
                            type: string
        """;

    [Fact]
    public void The_shape_reader_of_the_host_honours_the_max_facts_setting()
    {
        var configuration = Settings(("foundry:compatibility:max-facts", "1"));
        var services = Services(configuration);
        Cluster(services, configuration);

        using var provider = services.BuildServiceProvider(Validated);
        var refused = Assert.Throws<ContractNotReadableException>(() => provider.GetRequiredService<IContractShapes>().Shape(OneOperation));

        Assert.Equal(ContractNotReadableReason.TooLarge, refused.Reason);
    }

    [Fact]
    public void The_shape_reader_of_the_host_honours_the_max_facts_setting_for_a_gRPC_service()
    {
        var configuration = Settings(("foundry:compatibility:max-facts", "1"));
        var services = Services(configuration);
        Cluster(services, configuration);
        var service = new GrpcContractText("a.v1.S", ["syntax = \"proto3\"; package a.v1; service S { rpc Do (In) returns (In); } message In { string a = 1; }"]);

        using var provider = services.BuildServiceProvider(Validated);
        var refused = Assert.Throws<ContractNotReadableException>(() => provider.GetRequiredService<IContractShapes>().Shape(service.Text()));

        Assert.Equal(ContractNotReadableReason.TooLarge, refused.Reason);
    }

    [Fact]
    public void The_catalogue_module_brings_the_reading_of_microcks_its_pass_runs()
    {
        var configuration = Settings();
        var services = Services(configuration);
        Cluster(services, configuration);
        services.RemoveAll<IMicrocksExamplesGateway>();
        services.RemoveAll<ReadMicrocksExamplesUseCase>();
        services.AddCatalogueModule(configuration);

        using var provider = services.BuildServiceProvider(Validated);

        Assert.NotNull(provider.GetRequiredService<ReadMicrocksExamplesUseCase>());
    }

    [Fact]
    public void The_catalogue_module_brings_the_kept_readings_of_microcks_its_merged_examples_read()
    {
        var configuration = Settings();
        var services = Services(configuration);
        Cluster(services, configuration);
        services.RemoveAll<IKeptMicrocksReadingsGateway>();
        services.RemoveAll<Foundry.Application.Proposal.Published.IMergedExamples>();
        services.AddCatalogueModule(configuration);

        using var provider = services.BuildServiceProvider(Validated);

        Assert.Same(provider.GetRequiredService<IMicrocksReadingStoreGateway>(), provider.GetRequiredService<IKeptMicrocksReadingsGateway>());
    }

    [Fact]
    public void The_catalogue_module_builds_validated_with_the_cluster_of_the_host()
    {
        var configuration = Settings();
        var services = Services(configuration);
        Cluster(services, configuration);
        services.AddCatalogueModule(configuration);

        using var provider = services.BuildServiceProvider(Validated);

        Assert.NotNull(CatalogueModule.ProjectionPassOf(provider));
    }

    [Fact]
    public void Traffic_design_brings_the_proposal_reads_its_contract_changes_need()
    {
        var configuration = Settings();
        var services = Services(configuration);
        Cluster(services, configuration);
        services.RemoveAll<Foundry.Application.Proposal.IProposalRepositoryReads>();
        services.AddDesignModule(configuration);

        using var provider = services.BuildServiceProvider(Validated);

        Assert.NotNull(provider);
    }

    [Fact]
    public void Team_space_brings_the_proposal_reads_its_team_folder_sources_need()
    {
        var configuration = Settings();
        var services = Services(configuration);
        Cluster(services, configuration);
        services.RemoveAll<Foundry.Application.Proposal.IProposalRepositoryReads>();
        services.AddTeamSpaceModule(configuration);

        using var provider = services.BuildServiceProvider(Validated);

        Assert.NotNull(provider);
    }

    private sealed class SilentLogs : IGapFillingLog, IContractAuditLog, IContractChangeLog
    {
        public void SkillLeftOut(TeamSpaceId teamSpaceId, string file, string reason)
        {
        }

        public void CallNotJournaled(TeamSpaceId teamSpaceId)
        {
        }

        public void OutputsNotReadable(TeamSpaceId teamSpaceId, string failure)
        {
        }

        public void OutputsNotKept(TeamSpaceId teamSpaceId, string failure)
        {
        }

        public void LeftOut(string key, string reason)
        {
        }

        public void JournalNotKept(string file, string? failure)
        {
        }
    }
}
