using Foundry.Application.Design;
using Foundry.Application.FirstLaunch;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.Messages;
using Foundry.Infrastructure.Pending;
using Foundry.Infrastructure.Proposals;
using Foundry.Infrastructure.Settings;
using Foundry.Infrastructure.Traffic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Composition of the team space routes (EP-014-S02), the part of Java's <c>FoundryApp</c> they need: the settings, the
/// first launch, the team folder and its pull requests, the team memory, the skills, the values the traffic proposes to
/// the dictionaries and the validation of an edited value. Each team's <c>.foundry/</c> folder is read from disk by
/// <see cref="FileSystemTeamFolder"/> under <c>foundry.team-spaces.directory</c> (registered with <c>AddSingleton</c>: the
/// real adapter overrides any placeholder composed before it); the forges by <see cref="ForgeServices"/>; the team bindings
/// by <see cref="ConfiguredTeamBindings"/>. Each port without a production adapter yet is a <c>Pending…</c> placeholder
/// that fails closed, registered with <c>TryAdd</c> so that a real adapter composed first takes its place. Needs Traffic
/// observation (<c>AddFoundryTrafficObservation</c>) for the exchanges the dictionary proposals read.
/// </summary>
public static class TeamSpaceServices
{
    public static IServiceCollection AddFoundryTeamSpace(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddFoundryForges(configuration);
        AddAdapters(services, configuration);
        AddPlaceholders(services);
        AddUseCases(services);
        return services;
    }

    private static void AddAdapters(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(_ => new FileSystemTeamFolder(TrafficObservationServices.TeamSpacesDirectoryOf(configuration)));
        services.AddSingleton<ITeamFolderGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.AddSingleton<ITeamFolderFilesGateway>(provider => provider.GetRequiredService<FileSystemTeamFolder>());
        services.TryAddSingleton(_ => ConfiguredTeamBindings.Of(
            FoundrySettings.Text(configuration, "foundry.github.team-bindings"),
            FoundrySettings.Text(configuration, "foundry.azure-devops.team-bindings")));
        services.TryAddSingleton<ITeamBindings>(provider => provider.GetRequiredService<ConfiguredTeamBindings>());
        services.TryAddSingleton<IInstanceBindings>(provider => provider.GetRequiredService<ConfiguredTeamBindings>());
        services.TryAddSingleton<IPullRequestLanguagesGateway, TeamFolderPullRequestLanguages>();
        services.TryAddSingleton<ITeamFolderWording, MessagesTeamFolderWording>();
    }

    /// <summary>Not ported yet: fail closed until their stories land (see each class).</summary>
    private static void AddPlaceholders(IServiceCollection services)
    {
        services.TryAddSingleton<ITeamRepositoriesGateway, PendingTeamRepositories>();
        services.TryAddSingleton<PendingTeamSetups>();
        services.TryAddSingleton<ITeamSetupsGateway>(provider => provider.GetRequiredService<PendingTeamSetups>());
        services.TryAddSingleton<ISetupJournalGateway>(provider => provider.GetRequiredService<PendingTeamSetups>());
        services.TryAddSingleton<IMemoryJournalGateway, PendingMemoryJournal>();
        services.TryAddSingleton<ITeamSkillFilesGateway, PendingTeamSkills>();
        services.TryAddSingleton<PendingProposalReview>();
        services.TryAddSingleton<IProposalRepository>(provider => provider.GetRequiredService<PendingProposalReview>());
        services.TryAddSingleton<IValueConformance>(provider => provider.GetRequiredService<PendingProposalReview>());
    }

    private static void AddUseCases(IServiceCollection services)
    {
        services.TryAddSingleton<RepositoryAccess>();
        services.TryAddSingleton<RepositoryDeclaration>();
        services.TryAddSingleton<IdentifyRepositoryOwnerUseCase>();
        services.TryAddSingleton<RetrieveTeamDictionariesUseCase>();
        services.TryAddSingleton<RetrieveDiscardedValuesUseCase>();
        services.TryAddSingleton<DiscardTeamValueUseCase>();

        // Team space and first launch (E5.6).
        services.TryAddSingleton<RetrieveTeamSettingsUseCase>();
        services.TryAddSingleton<ListDictionariesUseCase>();
        services.TryAddSingleton<RetrieveTeamSetupUseCase>();
        services.TryAddSingleton<SetUpTeamSpaceUseCase>();
        services.TryAddSingleton<FindRepositoryContractsUseCase>();

        // Team folder and its pull requests (E5.3, E4.2, E4.7, PRD §19).
        services.TryAddSingleton(provider => new ReviseTeamFolder(
            provider.GetRequiredService<ITeamFolderFilesGateway>(), provider.GetRequiredService<ITeamFolderGateway>(),
            provider.GetRequiredService<IMemoryJournalGateway>()));
        services.TryAddSingleton<RetrieveTeamFolderUseCase>();
        services.TryAddSingleton<RetrieveSpaceSettingsUseCase>();
        services.TryAddSingleton<PreviewTeamFolderChangeUseCase>();
        services.TryAddSingleton<OpenTeamFolderPullRequestUseCase>();

        // Team memory, skills and the values the traffic proposes (E4.1, E4.2, E4.7).
        services.TryAddSingleton<RetrieveTeamMemoryUseCase>();
        services.TryAddSingleton<DiscardLearnedValueUseCase>();
        services.TryAddSingleton<ListTeamSkillsUseCase>();
        services.TryAddSingleton<ListDictionaryProposalsUseCase>();
        services.TryAddSingleton<DiscardObservedValueUseCase>();

        // The example editor's validation (E5.5).
        services.TryAddSingleton<ValidateEditedValueUseCase>();
    }
}
