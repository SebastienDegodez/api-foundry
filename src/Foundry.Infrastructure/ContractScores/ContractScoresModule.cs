using Foundry.Application.Catalogue;
using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.ContractScores;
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
/// document, and the last score of each API kept where the instance keeps its state, in files or in a database.
/// </summary>
public static class ContractScoresModule
{
    /// <summary>How long a person waits for Microcks before they read the last score.</summary>
    private static readonly TimeSpan ImportPatience = TimeSpan.FromSeconds(5);

    public static IServiceCollection AddContractScoresModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddCatalogueModule(configuration);
        services.AddClientGenerationModule(configuration);
        services.TryAddSingleton<IScorableContracts, CatalogueScorableContracts>();
        services.TryAddSingleton<IScoreReaders, CatalogueScoreReaders>();
        services.TryAddSingleton<IApisInUse, CatalogueApisInUse>();
        services.TryAddSingleton<IContractExpectations>(_ => Expectations());
        services.TryAddSingleton<IContractReadingsGateway>(provider => new ContractReadings(new OpenApiContractReadings(provider.GetRequiredService<IContractExpectations>())));
        if (services.TryAddDatabaseOfState(configuration))
        {
            services.TryAddSingleton<IScoreStoreGateway>(provider => new ScoreStore(new ApiDocumentRows(provider.GetRequiredService<IStateDatabase>(), ScoreStore.Table)));
            services.TryAddSingleton<IContributionStoreGateway>(provider => new ContributionStore(new ApiDocumentRows(provider.GetRequiredService<IStateDatabase>(), ContributionStore.Table)));
        }

        services.TryAddSingleton<IScoreStoreGateway>(_ => new ScoreStore(new ApiDocumentFiles(StoresModule.DecisionsDirectoryOf(configuration), ScoreStore.Folder)));
        services.TryAddSingleton<IContributionStoreGateway>(_ => new ContributionStore(new ApiDocumentFiles(StoresModule.DecisionsDirectoryOf(configuration), ContributionStore.Folder)));
        services.TryAddSingleton<IKeptContributionsGateway>(provider => provider.GetRequiredService<IContributionStoreGateway>());
        services.TryAddSingleton<IKeptScoresGateway>(provider => provider.GetRequiredService<IScoreStoreGateway>());
        services.TryAddSingleton<IImportedContract>(provider => new CatalogueImportedContract(provider.GetRequiredService<IServedContracts>(), provider.GetRequiredService<TimeProvider>(), ImportPatience));
        services.TryAddSingleton<ScoreContractsUseCase>();
        services.TryAddSingleton<KeepContributionsUseCase>();
        services.TryAddSingleton<ScoreContractUseCase>();
        services.TryAddSingleton<ReadContractScoreUseCase>();
        services.TryAddSingleton<AppraiseContractUseCase>();
        services.TryAddSingleton<ReadContractScoresUseCase>();
        services.TryAddSingleton<ReadContributionUseCase>();
        return services;
    }

    /// <summary>The reading of a contract alone, for an entry point without an instance.</summary>
    public static IContractReadingsGateway Readings() => new ContractReadings(new OpenApiContractReadings(Expectations()));

    private static ContractExpectationsReads Expectations() => new(ContractAuditsModule.Outlines());

    /// <summary>What the pass of the catalogue does for the scores, once the catalogue and the texts of its contracts are kept.</summary>
    public static Func<PassId, CancellationToken, Task> FollowingPassOf(IServiceProvider provider)
    {
        var score = provider.GetRequiredService<ScoreContractsUseCase>();
        return (pass, stopping) => score.HandleAsync(new ScoreContractsCommand(pass), stopping);
    }

    /// <summary>What the pass does then for what Foundry and Microcks add, whatever became of the scores.</summary>
    public static Func<PassId, CancellationToken, Task> ContributionPassOf(IServiceProvider provider)
    {
        var keep = provider.GetRequiredService<KeepContributionsUseCase>();
        return (pass, stopping) => keep.HandleAsync(new KeepContributionsCommand(pass), stopping);
    }
}
