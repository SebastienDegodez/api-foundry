using Foundry.Api.Access;
using Foundry.Api.Catalogue;
using Foundry.Api.ContractAudits;
using Foundry.Api.Design;
using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Api.Settings;
using Foundry.Api.Shared;
using Foundry.Api.TeamSpace;
using Foundry.Api.Traffic;
using Foundry.Api.Workflows;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.Ai;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.DomainEvents;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.TeamContext;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Api;

/// <summary>
/// The HTTP API of Foundry under <c>/api</c>, true to the HTTP API contract: signed in by OIDC, refusals answered in one
/// place, JSON generated at build time, one route group per feature.
/// </summary>
internal static class HttpApi
{
    public static IServiceCollection AddFoundryHttpApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddFoundrySecurity(configuration);
        services.AddFoundryJson();
        services.AddDesignModule(configuration);
        services.TryAddSingleton<IGapFillingLog, LoggedGapFilling>();
        services.AddDomainEventsModule();
        services.AddProposalModule(configuration);
        services.AddFoundryProposalPurge(configuration);
        services.AddFoundryPullRequestFollowUp(configuration);
        services.AddFoundryAutomaticMergeRetries(configuration);
        // EP-014-S05: after the proposals, whose Microcks, forges, bindings and checks it reads.
        services.TryAddSingleton<IContractAuditLog, LoggedContractAudit>();
        services.TryAddSingleton<IContractChangeLog, LoggedContractChanges>();
        services.AddContractAuditsModule(configuration);
        // EP-014-S03: the AI engines (a setting that cannot be used stops the start) and their use cases.
        services.AddAiModule(configuration);
        services.AddHostedService(provider => new AiStartCheckService(AiModule.StartCheckOf(provider)));
        services.AddAiUseCases();
        services.TryAddSingleton(_ => HarUploadLimits.From(configuration));
        services.AddSingleton<HarImports>();
        services.AddSingleton<ContractAppraisals>();
        // EP-014-S02: after the other compositions, so an adapter they register first wins (TryAdd).
        services.AddTeamSpaceModule(configuration);
        // EP-001-S01: the catalogue of the portal, after the proposals, whose Microcks and bindings its projection reads.
        services.AddFoundryCatalogueProjection(configuration);
        services.AddAccessModule(configuration);
        services.AddExceptionHandler<RefusalHandler>();
        services.AddProblemDetails();
        // A request that does not read is refused with its reason, in production too, where the host answers a status alone.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        return services;
    }

    public static WebApplication MapFoundryHttpApi(this WebApplication app)
    {
        // An AI setting that cannot be used stops the start, naming it, rather than the first call to an engine.
        _ = app.Services.GetRequiredService<IAiEngineGateway>();
        // A composition that misses what a generation needs (AI adapters and use cases, the gap filling log) stops the
        // start too, rather than the first generation.
        _ = app.Services.GetRequiredService<FillExampleGapsUseCase>();
        _ = app.Services.GetRequiredService<ProposeContractExamplesUseCase>();
        // A staleness threshold of the catalogue that cannot be used stops the start, naming its setting, rather than the
        // first reading of the catalogue.
        _ = app.Services.GetRequiredService<StalenessThreshold>();
        // The languages of the typed clients (foundry.clients.languages): one Foundry does not know, or none, stops the start,
        // naming it, rather than the first person who opens the « SDK » tab.
        _ = app.Services.GetRequiredService<OfferedLanguages>();
        // The storage of the state (foundry.storage.mode): a SQLite database missing, or at another version of the schema
        // than this Foundry reads, stops the start, naming both versions, rather than the first request.
        _ = app.Services.GetRequiredService<IProposalRepository>();
        app.UseBrowserProtection();
        app.UseExceptionHandler();
        app.UseStatusCodePages(RefusalHandler.SayWhyUnreadAsync);
        // The page's files come before the sign-in: the page itself asks who is signed in.
        app.UseFoundryWebPage();
        app.UseFoundrySecurity();
        var api = app.MapGroup("/api").RequireAuthorization()
            .MapMessages()
            .MapContracts()
            .MapAiEngines()
            .MapScenarioWorkflows()
            .MapArazzoExamples()
            .MapProposalDiscarding()
            .MapPullRequestClosing()
            .MapAlgorithms()
            .MapMicrocksConnection(app.Configuration)
            .MapStorageConnection(app.Configuration)
            .MapTraffic(app.Configuration)
            .MapTrafficContracts()
            .MapTrafficWorkflows()
            .MapHarImport()
            .MapDivergences()
            .MapPathPatterns()
            .MapTrafficCounts()
            .MapProposalOverview()
            .MapProposedContracts()
            .MapContractEvolutions()
            .MapTeamSpace(app.Configuration)
            .MapTeamFolder()
            .MapTeamMemory()
            .MapAgentTeamContext()
            .MapEditedValueValidation()
            .MapContractAudits()
            .MapContractCorrection()
            .MapContractChanges()
            .MapCatalogue()
            .MapSdkRepositories()
            .MapSubscriptions()
            .MapMigrationGuides()
            .MapCalendar()
            .MapVisibility()
            .MapContractScore()
            .MapContractText()
            .MapContribution()
            .MapApiGuides()
            .MapAgentCards()
            .MapRecette()
            .MapPartnerOpenings()
            .MapPartnerMocks()
            .MapPartnerCompanies()
            .MapTeamSpaces()
            .MapSpaceArchives()
            .MapSpaceRepositories()
            .MapApiAssignments()
            .MapApiClaims()
            .MapOtherTeamClaims()
            .MapApiDeletions()
            .MapSpaceRoles()
            .MapPersonalTokens()
            .MapMyAgents()
            .MapJoinRequests()
            .MapTrustedForges()
            .MapIdentityProvider()
            .MapTrustedPipelines()
            .MapApiRights()
            .MapApiContext()
            .MapAgentConnection(app.Configuration);
        // EP-006-S01 (FR-601, FR-603): the « Portail partenaires », for the people of a partner company alone, outside the
        // internal routes, which refuse them.
        app.MapGroup("/api/partner").RequireAuthorization(FoundrySecurity.PartnerPolicy).MapPartnerPortal().MapPartnerPortalAddresses();
        // EP-007: the contract an SDK is generated from, and the one a trusted pipeline reads, outside the internal routes too, which refuse the token of a CI.
        app.MapGroup("/api").RequireAuthorization(SdkPipelines.Policy).MapSdkContracts().MapPipelineContracts();
        // EP-002-S02 (FR-202): the index of the catalogue for an agent, at the root of the portal.
        app.MapCatalogueIndex();
        api.MapGroup("/proposals")
            .MapProposalGeneration()
            .MapScenarioFileCheck()
            .MapProposalReview()
            .MapProposalDelivery();
        return app;
    }
}
