using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.ContractAudits;
using Foundry.Infrastructure.ContractScores.Contract;
using Foundry.Infrastructure.ContractScores.Contributions;
using Foundry.Infrastructure.Stores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// Composition of the scores of the contracts: the contracts and the readers the catalogue publishes, the SDKs the client generation knows, the reading of an OpenAPI
/// document, and the last score of each API with the scorings to do kept where the instance keeps its state, in files or in a database.
/// </summary>
public static class ContractScoresModule
{
    public static IServiceCollection AddContractScoresModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddCatalogueModule(configuration);
        services.AddClientGenerationModule(configuration);
        services.TryAddSingleton<IScorableContracts, CatalogueScorableContracts>();
        services.TryAddSingleton<IScoreReaders, CatalogueScoreReaders>();
        services.TryAddSingleton<IApisInUse, CatalogueApisInUse>();
        services.TryAddSingleton<ITeamApis, CatalogueTeamApis>();
        services.TryAddSingleton<IAuditedDefects, GovernedAuditedDefects>();
        services.TryAddSingleton<IContractExpectations>(_ => Expectations());
        services.TryAddSingleton<IContractReadingsGateway>(provider => new ContractReadings(new OpenApiContractReadings(provider.GetRequiredService<IContractExpectations>())));
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IScoreStoreGateway>(provider => new ScoreStore(new ApiDocumentRows(provider.GetRequiredService<IStateDatabase>(), ScoreStore.Table)));
            services.TryAddSingleton<IContributionStoreGateway>(provider => new ContributionStore(new ApiDocumentRows(provider.GetRequiredService<IStateDatabase>(), ContributionStore.Table)));
            services.TryAddSingleton<IScoringTaskRepository>(provider => new ScoringTaskStore(new ApiDocumentRows(provider.GetRequiredService<IStateDatabase>(), ScoringTaskStore.Table)));
        }

        services.TryAddSingleton<IScoreStoreGateway>(_ => new ScoreStore(new ApiDocumentFiles(StoresModule.DecisionsDirectoryOf(configuration), ScoreStore.Folder)));
        services.TryAddSingleton<IContributionStoreGateway>(_ => new ContributionStore(new ApiDocumentFiles(StoresModule.DecisionsDirectoryOf(configuration), ContributionStore.Folder)));
        services.TryAddSingleton<IScoringTaskRepository>(_ => new ScoringTaskStore(new ApiDocumentFiles(StoresModule.DecisionsDirectoryOf(configuration), ScoringTaskStore.Folder)));
        services.TryAddSingleton<IKeptContributionsGateway>(provider => provider.GetRequiredService<IContributionStoreGateway>());
        services.TryAddSingleton<IKeptScoresGateway>(provider => provider.GetRequiredService<IScoreStoreGateway>());
        services.TryAddSingleton<PlanScoringsUseCase>();
        services.TryAddSingleton<RunScoringsUseCase>();
        services.TryAddSingleton<RestartScoringUseCase>();
        services.TryAddSingleton<ReadScoringUseCase>();
        services.TryAddSingleton<KeepContributionsUseCase>();
        services.TryAddSingleton<ReadContractScoreUseCase>();
        services.TryAddSingleton<AppraiseContractUseCase>();
        services.TryAddSingleton<ReadContractScoresUseCase>();
        services.TryAddSingleton<ReadContributionUseCase>();
        services.TryAddSingleton<ListAgentFindingsUseCase>();
        return services;
    }

    /// <summary>The reading of a contract alone, for an entry point without an instance.</summary>
    public static IContractReadingsGateway Readings() => new ContractReadings(new OpenApiContractReadings(Expectations()));

    private static ContractExpectationsReads Expectations() => new(ContractAuditsModule.Outlines());

    /// <summary>What the pass of the catalogue does for the scores, those to do planned then done, once the catalogue and the texts of its contracts are kept.</summary>
    public static Func<PassId, CancellationToken, Task> FollowingPassOf(IServiceProvider provider)
    {
        var plan = provider.GetRequiredService<PlanScoringsUseCase>();
        var run = provider.GetRequiredService<RunScoringsUseCase>();
        var passes = provider.GetRequiredService<ScoringPasses>();
        var steps = CatalogueModule.StepsOf(
            (pass, stopping) => plan.HandleAsync(new PlanScoringsCommand(pass), stopping),
            (pass, stopping) => run.HandleAsync(new RunScoringsCommand(pass), stopping));
        // Both alone: a scoring under way elsewhere never writes over what is planned here.
        return (pass, stopping) => passes.AloneAsync(token => steps(pass, token), stopping);
    }

    /// <summary>What the host does every minute between the passes of the catalogue: the scorings that are due, by one replica at a time.</summary>
    public static Func<PassId, CancellationToken, Task> ScoringPassOf(IServiceProvider provider)
    {
        var run = provider.GetRequiredService<RunScoringsUseCase>();
        var passes = provider.GetRequiredService<ScoringPasses>();
        return (pass, stopping) => passes.AloneAsync(token => run.HandleAsync(new RunScoringsCommand(pass), token), stopping);
    }

    /// <summary>What the pass does then for what Foundry and Microcks add, whatever became of the scores.</summary>
    public static Func<PassId, CancellationToken, Task> ContributionPassOf(IServiceProvider provider)
    {
        var keep = provider.GetRequiredService<KeepContributionsUseCase>();
        return (pass, stopping) => keep.HandleAsync(new KeepContributionsCommand(pass), stopping);
    }
}
