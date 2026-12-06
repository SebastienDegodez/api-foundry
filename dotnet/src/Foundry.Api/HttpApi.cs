using Foundry.Api.ContractAudits;
using Foundry.Api.Design;
using Foundry.Api.Proposals;
using Foundry.Api.Security;
using Foundry.Api.Settings;
using Foundry.Api.Shared;
using Foundry.Api.TeamSpace;
using Foundry.Api.Traffic;
using Foundry.Application.ContractAudits;
using Foundry.Application.Proposal;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.TeamContext;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Api;

/// <summary>
/// The HTTP API of Foundry under <c>/api</c>, at the contract of the Java API (<c>docs/migration/foundry-api-java.yaml</c>):
/// signed in by OIDC, refusals answered in one place, JSON generated at build time, one route group per feature.
/// </summary>
internal static class HttpApi
{
    public static IServiceCollection AddFoundryHttpApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddFoundrySecurity(configuration);
        services.AddFoundryJson();
        services.AddFoundryContracts(configuration);
        services.AddFoundryProposals(configuration);
        services.AddFoundryProposalPurge(configuration);
        // EP-014-S05: after the proposals, whose Microcks, forges, bindings and checks it reads.
        services.TryAddSingleton<IContractAuditLog, LoggedContractAudit>();
        services.TryAddSingleton<IContractChangeLog, LoggedContractChanges>();
        services.AddFoundryContractAudits(configuration);
        services.AddFoundryTrafficDesign(configuration);
        services.AddSingleton<HarImports>();
        // EP-014-S02: after any composition that registers real adapters for its placeholders (TryAdd).
        services.AddFoundryTeamSpace(configuration);
        services.AddExceptionHandler<RefusalHandler>();
        services.AddProblemDetails();
        return services;
    }

    public static WebApplication MapFoundryHttpApi(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseFoundrySecurity();
        var api = app.MapGroup("/api").RequireAuthorization()
            .MapMessages()
            .MapContracts()
            .MapAlgorithms()
            .MapMicrocksConnection(app.Configuration)
            .MapTraffic(app.Configuration)
            .MapTrafficContracts()
            .MapTrafficWorkflows()
            .MapHarImport()
            .MapDivergences()
            .MapPathPatterns()
            .MapProposalOverview()
            .MapTeamSpace(app.Configuration)
            .MapTeamFolder()
            .MapTeamMemory()
            .MapEditedValueValidation()
            .MapContractAudits()
            .MapContractCorrection()
            .MapContractChanges();
        api.MapGroup("/proposals")
            .MapProposalGeneration()
            .MapProposalReview()
            .MapProposalDelivery();
        return app;
    }
}
