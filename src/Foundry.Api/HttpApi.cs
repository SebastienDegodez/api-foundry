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
using Foundry.Domain.Proposal;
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
        services.AddFoundryContracts(configuration);
        services.TryAddSingleton<IGapFillingLog, LoggedGapFilling>();
        services.AddFoundryDomainEvents();
        services.AddFoundryProposals(configuration);
        services.AddFoundryProposalPurge(configuration);
        services.AddFoundryPullRequestFollowUp(configuration);
        // EP-014-S05: after the proposals, whose Microcks, forges, bindings and checks it reads.
        services.TryAddSingleton<IContractAuditLog, LoggedContractAudit>();
        services.TryAddSingleton<IContractChangeLog, LoggedContractChanges>();
        services.AddFoundryContractAudits(configuration);
        services.AddFoundryTrafficDesign(configuration);
        // EP-014-S03: the AI engines (a setting that cannot be used stops the start) and the workflows from scenarios.
        services.AddFoundryAi(configuration);
        services.AddHostedService<AiStartCheckService>();
        services.AddFoundryAiUseCases();
        services.AddFoundryScenarioWorkflows();
        services.AddSingleton<HarImports>();
        // EP-014-S02: after the other compositions, so an adapter they register first wins (TryAdd).
        services.AddFoundryTeamSpace(configuration);
        // EP-001-S01: the catalogue of the portal, after the proposals, whose Microcks and bindings its projection reads.
        services.AddFoundryCatalogueProjection(configuration);
        services.AddExceptionHandler<RefusalHandler>();
        services.AddProblemDetails();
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
        // The storage of the state (foundry.storage.mode): a SQLite database missing, or at another version of the schema
        // than this Foundry reads, stops the start, naming both versions, rather than the first request.
        _ = app.Services.GetRequiredService<IProposalRepository>();
        app.UseExceptionHandler();
        app.UseFoundrySecurity();
        var api = app.MapGroup("/api").RequireAuthorization()
            .MapMessages()
            .MapContracts()
            .MapAiEngines()
            .MapScenarioWorkflows()
            .MapArazzoExamples()
            .MapAlgorithms()
            .MapMicrocksConnection(app.Configuration)
            .MapTraffic(app.Configuration)
            .MapTrafficContracts()
            .MapTrafficWorkflows()
            .MapHarImport()
            .MapDivergences()
            .MapPathPatterns()
            .MapTrafficCounts()
            .MapProposalOverview()
            .MapProposedContracts()
            .MapTeamSpace(app.Configuration)
            .MapTeamFolder()
            .MapTeamMemory()
            .MapEditedValueValidation()
            .MapContractAudits()
            .MapContractCorrection()
            .MapContractChanges()
            .MapCatalogue();
        api.MapGroup("/proposals")
            .MapProposalGeneration()
            .MapScenarioFileCheck()
            .MapProposalReview()
            .MapProposalDelivery();
        return app;
    }
}
