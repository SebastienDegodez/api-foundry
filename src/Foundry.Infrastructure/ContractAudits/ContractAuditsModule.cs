using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Application.Shared;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.ContractCorrection;
using Foundry.Infrastructure.Design;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;
using Foundry.SharedKernel.Events;
using Foundry.Toolkit.Messages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Composition of the contract audit and its correction (EP-014-S05): the audits kept on disk
/// (<see cref="StoresModule"/>), the team folder's setups, contract sources and audit rules, the YAML outline reader
/// and editor, the shape reader of the compatibility (<c>foundry.compatibility.max-facts</c>, 250000 by default) and the
/// words of the correction's pull request. It runs after <c>AddProposalModule</c>, which composes Microcks, the
/// forges, the team bindings, the checks of E1.10 and the pull request languages it reads; the host registers the two
/// logs (<see cref="IContractAuditLog"/>, <see cref="IContractChangeLog"/>) before it.
/// </summary>
public static class ContractAuditsModule
{
    /// <summary>The outlines of the contracts, for a host that composes by hand (the command line) and holds no adapter of its own.</summary>
    public static IContractOutlines Outlines() => new YamlContractOutlines();

    /// <summary>The ruleset the folder of a team space under <paramref name="directory"/> chooses (E1.18), for the command line: the one the Quality screen applies.</summary>
    public static async Task<Ruleset> RulesetOfAsync(string directory, TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        (await new TeamAuditRuleChoices(TeamSpaceModule.AuditRulesOf(directory)).OfAsync(teamSpace, cancellationToken)).RulesetOf(teamSpace);

    /// <summary>The contract file under <paramref name="workingDirectory"/>, named after its file name, for the command line (E1.1).</summary>
    public static Task<ContractDocument> ReadContractAsync(string workingDirectory, string file, CancellationToken cancellationToken) =>
        ContractFiles.ReadAsync(workingDirectory, file, cancellationToken);

    /// <summary>The path as written, normalized: repeated separators are one, a trailing one is dropped.</summary>
    public static string Displayed(string path) => ContractFiles.Displayed(path);

    /// <summary>Where the SARIF report locates the contract file: relative to the working directory, or a <c>file:</c> URI outside it.</summary>
    public static string LocationOf(string path, string workingDirectory) => ArtifactLocation.Of(path, workingDirectory);

    /// <summary>What <c>foundry audit</c> prints, in the words of <paramref name="messages"/>, one line per entry.</summary>
    public static IReadOnlyList<string> ConsoleLines(MessageBundle messages, ContractAudit audit) => new AuditConsoleReport(messages).Lines(audit);

    /// <summary>Writes the SARIF report of the command line under <paramref name="workingDirectory"/> (E1.19), in English, its rules worded by the message files of the command line.</summary>
    public static Task WriteSarifAsync(string workingDirectory, string file, ContractAudit audit, CancellationToken cancellationToken) =>
        ContractFiles.WriteAsync(workingDirectory, file, destination =>
            new SarifReport(new MessageRuleWording(MessageBundle.ForCommandLine(Language.English))).WriteAsync(audit, destination, cancellationToken), cancellationToken);

    /// <summary>Writes the SARIF report the HTTP API serves, in English, its rules worded by the message files of the web page.</summary>
    public static Task ServeSarifAsync(Stream destination, ContractAudit audit, CancellationToken cancellationToken) =>
        new SarifReport(MessageRuleWording.OfHttpApi(Language.English)).WriteAsync(audit, destination, cancellationToken);

    public static IServiceCollection AddContractAuditsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddStoresModule(configuration);
        services.AddTeamFolder(configuration);
        services.TryAddSingleton<IContractOutlines, YamlContractOutlines>();
        services.TryAddSingleton<IContractEditor, YamlContractEditor>();
        services.TryAddSingleton<IContractShapes>(_ => ContractShapesByKind.From(configuration));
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
        services.TryAddSingleton<IContractOwners, OwnedApis>();
        services.TryAddSingleton<IOwnedApis>(provider => provider.GetRequiredService<IContractOwners>());
        services.TryAddSingleton<IDesignContractOwners, OwnedApisOfDesign>();
        services.TryAddSingleton<IDesignOwnedApis>(provider => provider.GetRequiredService<IDesignContractOwners>());
        services.TryAddSingleton<IOwnedAuditSources>(provider => new OwnedAuditSourceReader(
            new AuditsOfOwnedApis(provider.GetRequiredService<IContractAuditsGateway>(),
                new UnownedOrDeletedApis(provider.GetRequiredService<IUnownedApis>(), provider.GetRequiredService<IDeletedApis>())),
            provider.GetRequiredService<IDesignContractOwners>(), provider.GetRequiredService<IDeclaredRepositories>(), provider.GetRequiredService<IPrimarySources>()));
        services.TryAddSingleton<IAuditContractsSources, AuditContractSourceReader>();
        services.TryAddSingleton<ITeamContractSources, TeamContractSourcesReader>();
        services.TryAddSingleton<ITeamSpaceBindings, TeamSpaceBindings>();
        services.TryAddSingleton<ITeamRepositoryBindings, TeamRepositoryBindings>();
        services.TryAddSingleton<AuditContractsUseCase>();
        services.TryAddSingleton<ListContractAuditsUseCase>();
        services.TryAddSingleton<RetrieveContractAuditUseCase>();
        services.TryAddSingleton<ListAuditRulesUseCase>();
        services.TryAddSingleton<IAuditedRules, AuditedRules>();

        services.TryAddSingleton<IContractCorrections, ContractCorrectionAnswers>();
        services.TryAddSingleton<IContractUpdates, ContractUpdateAnswers>();
        services.TryAddSingleton<IContractCompatibilities, ContractCompatibilities>();
        services.TryAddSingleton<IContractLinks, ContractLinkAnswers>();
        services.TryAddSingleton<IContractCorrectionAnswers, GovernedCorrections>();
        services.TryAddSingleton<IProposedCompatibility, GovernedCompatibility>();
        services.TryAddSingleton<IContractChangeSources, ContractChangeSources>();
        services.TryAddSingleton<IContractLinkProposals, GovernedContractLinks>();
        // Scoped: the publisher of the domain events is scoped, so that its handlers resolve in the request's scope.
        services.TryAddScoped<IContractChangeJournal>(provider => new ContractChangeJournal(
            provider.GetRequiredService<IContractChangeJournalGateway>(), provider.GetRequiredService<IDecisionClock>(),
            provider.GetRequiredService<IContractChangeLog>(), provider.GetRequiredService<IDomainEventPublisher>()));
        services.TryAddSingleton<IOpenedContractChanges, ContractChangeOpenings>();
        services.TryAddSingleton<PreviewContractCorrectionUseCase>();
        services.TryAddScoped<OpenContractCorrectionPullRequestUseCase>();
        services.TryAddSingleton<RetrieveOpenedContractCorrectionUseCase>();
        // One journal, one instance per process: the read port is the same instance as the gateway.
        services.TryAddSingleton<IKeptContractChangesGateway>(provider => provider.GetRequiredService<IContractChangeJournalGateway>());
        services.TryAddSingleton<ListContractChangesUseCase>();

        // EP-014-S03: the primary and secondary source of each contract (E2.4).
        services.TryAddSingleton<ListContractSourcesUseCase>();
        return services;
    }
}
