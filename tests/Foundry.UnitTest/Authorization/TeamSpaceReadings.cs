using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Authorization;

/// <summary>The readings of Team context, by the name the feature gives them.</summary>
internal static class TeamSpaceReadings
{
    private static readonly RepositoryBranch Branch = RepositoryBranch.Of(Forge.GitHub, "acme/payments", "main");

    public static IReadOnlyDictionary<string, Reading> ByName { get; } = new Dictionary<string, Reading>(StringComparer.Ordinal)
    {
        ["les réglages de l'équipe"] = (ports, space, user, token) =>
            new RetrieveTeamSettingsUseCase(ports.Of<ITeamFolderGateway>(), user)
                .RetrieveAsync(space, token),
        ["les dictionnaires"] = (ports, space, user, token) =>
            new ListDictionariesUseCase(ports.Of<ITeamFolderGateway>(), user)
                .ListAsync(space, token),
        ["le dossier d'équipe"] = (ports, space, user, token) =>
            new RetrieveTeamFolderUseCase(ports.Of<ITeamFolderGateway>(), ports.Of<ITeamFolderFilesGateway>(), ports.Of<ITeamRepositoryReads>(), user)
                .HandleAsync(new RetrieveTeamFolderQuery(space), token),
        ["la mémoire de l'équipe"] = (ports, space, user, token) =>
            new RetrieveTeamMemoryUseCase(ports.Of<IKeptMemoryGateway>(), ports.Of<ITeamFolderGateway>(), user)
                .HandleAsync(new RetrieveTeamMemoryQuery(space), token),
        ["les skills"] = (ports, space, user, token) =>
            new ListTeamSkillsUseCase(ports.Of<ITeamSkillFilesGateway>(), user)
                .ListAsync(space, token),
        ["les contrats d'un dépôt"] = (ports, space, user, token) =>
            new FindRepositoryContractsUseCase(ports.Of<IBranchFiles>(), ports.Of<ITeamBindings>(), user)
                .FindAsync(new FindRepositoryContractsQuery(space, Branch, new ContractFilePattern("api/*.yaml")), token).AsTask(),
    };
}
