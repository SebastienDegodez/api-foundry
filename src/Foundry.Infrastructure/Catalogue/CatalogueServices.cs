using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Contract;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.Stores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Composition of the catalogue (FR-101, FR-102): the store of its internal view in <c>foundry.decisions.directory</c>,
/// the lock that lets one replica project at a time, the projection and the reading of the catalogue, with the staleness
/// threshold of the instance (NFR-03): <c>foundry.catalogue.stale-after</c> (<c>FOUNDRY_CATALOGUE_STALE_AFTER</c>), an
/// ISO-8601 duration (<c>P7D</c>, the default) or a number and a unit (<c>7d</c>, <c>12h</c>), read when the threshold is
/// first resolved, which the composition root does at the start: one that cannot be read, zero or negative stops the start
/// naming it. A threshold registered before is kept and the setting left unread. The pass audits the contract of each API
/// whose contract changed (EP-001-S03) with the contract audits of Contract governance (<c>AddFoundryContractAudits</c>:
/// the outlines and the rulesets of the teams), the text of the contract read from Microcks.
/// </summary>
public static class CatalogueServices
{
    public const string StaleAfter = "foundry.catalogue.stale-after";

    private static readonly TimeSpan StandardStaleAfter = TimeSpan.FromDays(7);

    public static IServiceCollection AddFoundryCatalogue(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ICatalogueStoreGateway>(_ => new FileCatalogueStore(StoreServices.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton(_ => new CatalogueProjectionLock(StoreServices.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton(_ => StalenessThresholdOf(configuration));
        // EP-001-S03: the dated summary of the audit of each contract that changed.
        services.TryAddSingleton<RetrieveImportedContractTextUseCase>();
        services.TryAddSingleton<AuditImportedContractUseCase>();
        // EP-003-S02: the versions the pull requests of the bound repositories propose, compared with the version in force.
        services.AddFoundryForges(configuration);
        services.TryAddSingleton<PullRequestContracts>();
        services.TryAddSingleton<IdentifyContractVersionUseCase>();
        services.TryAddSingleton<RetrieveImportedContractUseCase>();
        services.TryAddSingleton<ClassifyCompatibilityUseCase>();
        services.TryAddSingleton<ProjectCatalogueUseCase>();
        services.TryAddSingleton<ReadCatalogueUseCase>();
        services.TryAddSingleton<ReadApiChangesUseCase>();
        // EP-001-S04: the page of an operation, its fields, types and rules, and the address of the mock of its API.
        services.TryAddSingleton<IApiOperationsStoreGateway>(_ => new FileApiOperationsStore(StoreServices.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton<IContractDescriptions, YamlContractDescriptions>();
        services.TryAddSingleton<DescribeContractOperationsUseCase>();
        services.TryAddSingleton<ProjectApiOperationsUseCase>();
        services.TryAddSingleton(provider => new ReadApiOperationUseCase(
            provider.GetRequiredService<ICatalogueStoreGateway>(), provider.GetRequiredService<IApiOperationsStoreGateway>(),
            provider.GetRequiredService<StalenessThreshold>(), null, provider.GetRequiredService<TimeProvider>()));
        return services;
    }

    private static StalenessThreshold StalenessThresholdOf(IConfiguration configuration)
    {
        try
        {
            return new StalenessThreshold(FoundrySettings.Duration(configuration, StaleAfter, StandardStaleAfter));
        }
        catch (Exception unusable) when (unusable is FormatException or OverflowException or ArgumentException)
        {
            // Stryker disable once String : exception message
            throw new ArgumentException($"{StaleAfter} cannot be read: {unusable.Message}", nameof(configuration), unusable);
        }
    }
}
