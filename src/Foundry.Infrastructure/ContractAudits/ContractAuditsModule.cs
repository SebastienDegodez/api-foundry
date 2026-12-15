using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.ContractCorrection;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Composition of the contract audit and its correction (EP-014-S05): the audits kept on disk
/// (<see cref="StoreServices"/>), the team folder's setups, contract sources and audit rules, the YAML outline reader
/// and editor, the shape reader of the compatibility (<c>foundry.compatibility.max-facts</c>, 250000 by default) and the
/// words of the correction's pull request. It runs after <c>AddFoundryProposals</c>, which composes Microcks, the
/// forges, the team bindings, the checks of E1.10 and the pull request languages it reads; the host registers the two
/// logs (<see cref="IContractAuditLog"/>, <see cref="IContractChangeLog"/>) before it.
/// </summary>
public static class ContractAuditsModule
{
    /// <summary>The outlines of the contracts, for a host that composes by hand (the command line) and holds no adapter of its own.</summary>
    public static IContractOutlines Outlines() => new YamlContractOutlines();

    /// <summary>The contract files read and written under <paramref name="workingDirectory"/>, for the command line.</summary>
    public static IContractFilesGateway FilesOf(string workingDirectory) => new ContractFiles(workingDirectory);

    /// <summary>What <c>foundry audit</c> prints, in the words of <paramref name="messages"/>.</summary>
    public static IConsoleAuditReportGateway ConsoleReportOf(MessageBundle messages) => new AuditConsoleReport(messages);

    /// <summary>The SARIF report the command line writes, its rules worded by the message files of the command line.</summary>
    public static ISarifAuditReportGateway SarifReportOfCommandLine(Language language) =>
        new SarifReport(new MessageRuleWording(MessageBundle.ForCommandLine(language)));

    /// <summary>The SARIF report the HTTP API serves, its rules worded by the message files of the web page.</summary>
    public static ISarifAuditReportGateway SarifReportOfHttpApi(Language language) => new SarifReport(MessageRuleWording.OfHttpApi(language));

    public static IServiceCollection AddContractAuditsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddFoundryStores(configuration);
        services.AddTeamFolder(configuration);
        services.TryAddSingleton<IContractOutlines, YamlContractOutlines>();
        services.TryAddSingleton<IContractEditor, YamlContractEditor>();
        services.TryAddSingleton<IContractShapes>(_ => new YamlContractShapes(
            FoundrySettings.LargeNumber(configuration, "foundry.compatibility.max-facts", YamlContractShapes.FactLimit)));
        services.TryAddSingleton<IContractCorrectionWording, MessagesContractCorrectionWording>();

        services.TryAddSingleton<ITeamSpaceContracts, TeamSpaceContracts>();
        services.TryAddSingleton<IDeclaredContractFiles, TeamDeclaredContractFiles>();
        services.TryAddSingleton<ITeamSpacePrimarySources, TeamSpacePrimarySources>();
        services.TryAddSingleton<IPrimarySources, TeamPrimarySources>();
        services.TryAddSingleton<ITeamSpaceAuditRules, TeamSpaceAuditRules>();
        services.TryAddSingleton<IAuditRuleChoices, TeamAuditRuleChoices>();
        services.TryAddSingleton<IDeclaredRepositories, TeamDeclaredRepositories>();
        services.TryAddSingleton<IContractDepartures, DesignContractDepartures>();
        services.TryAddSingleton<IDesignContractDepartures, ContractDeparturesOfDesign>();
        services.TryAddSingleton<ITeamContracts, DesignTeamContracts>();
        services.TryAddSingleton<IDesignTeamContracts, TeamContractsOfDesign>();
        services.TryAddSingleton<IImportedContractTexts, DesignImportedContractTexts>();
        services.TryAddSingleton<IDesignImportedContractTexts, ImportedContractTextsOfDesign>();
        services.TryAddSingleton<IOwnedApis, OwnedApis>();
        services.TryAddSingleton<IDesignOwnedApis, OwnedApisOfDesign>();
        services.TryAddSingleton<IOwnedAuditSources, OwnedAuditSourceReader>();
        services.TryAddSingleton<IAuditContractsSources, AuditContractSourceReader>();
        services.TryAddSingleton<ITeamContractSources, TeamContractSourcesReader>();
        services.TryAddSingleton<ITeamSpaceBindings, TeamSpaceBindings>();
        services.TryAddSingleton<ITeamRepositoryBindings, TeamRepositoryBindings>();
        services.TryAddSingleton<AuditContractsUseCase>();
        services.TryAddSingleton<ListContractAuditsUseCase>();
        services.TryAddSingleton<RetrieveContractAuditUseCase>();
        services.TryAddSingleton<ListAuditRulesUseCase>();

        services.TryAddSingleton<IContractCorrections, ContractCorrectionAnswers>();
        services.TryAddSingleton<IContractUpdates, ContractUpdateAnswers>();
        services.TryAddSingleton<IContractCompatibilities, ContractCompatibilities>();
        services.TryAddSingleton<IContractLinks, ContractLinkAnswers>();
        services.TryAddSingleton<IContractCorrectionAnswers, GovernedCorrections>();
        services.TryAddSingleton<IProposedCompatibility, GovernedCompatibility>();
        services.TryAddSingleton<IContractChangeSources, ContractChangeSources>();
        services.TryAddSingleton<IContractLinkProposals, GovernedContractLinks>();
        services.TryAddSingleton<IContractChangeJournal>(provider => new ContractChangeJournal(
            provider.GetRequiredService<IContractChangeJournalGateway>(), provider.GetRequiredService<IDecisionClock>(),
            provider.GetRequiredService<IContractChangeLog>()));
        services.TryAddSingleton<PreviewContractCorrectionUseCase>();
        services.TryAddSingleton<OpenContractCorrectionPullRequestUseCase>();
        services.TryAddSingleton<ListContractChangesUseCase>();

        // EP-014-S03: the primary and secondary source of each contract (E2.4).
        services.TryAddSingleton<ListContractSourcesUseCase>();
        return services;
    }
}
