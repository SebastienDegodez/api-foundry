using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using static Foundry.Application.TeamSpace.TeamFolderOverviewViewModel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="RetrieveTeamFolderQuery"/>: reads the team space's own folder only (§11 Isolation) and writes nothing.
/// A dictionary a generation cannot read is still listed, with no field and no value, and a threshold that is not one is
/// given as written, so that both can be fixed (E5.3). The repositories listed are those the team space reaches: named in
/// its settings and bound to it by an administrator (<see cref="ITeamRepositoryReads"/>).
/// </summary>
public sealed class RetrieveTeamFolderUseCase(
    ITeamFolderGateway teamFolder,
    ITeamFolderFilesGateway files,
    ITeamRepositoriesGateway repositories,
    ITeamRepositoryReads reads)
{
    public TeamFolderOverviewViewModel Handle(RetrieveTeamFolderQuery query)
    {
        var teamSpaceId = query.TeamSpaceId;
        var dictionaries = teamFolder.Dictionaries(teamSpaceId).Select(name => Editable(teamSpaceId, name)).ToValueList();
        var allowed = repositories.Repositories(teamSpaceId).Names()
            .Where(name => RepositoryReach.Allows(reads.SettingsOf(teamSpaceId), () => reads.BoundTo(teamSpaceId), name))
            .Select(name => new AllowedRepository(name.Forge.Identifier, name.Value)).ToValueList();
        // Stryker disable once String : a text without a confidenceThreshold line reads Unset, as the empty text does
        var configuration = new ConfigurationText(files.ConfigurationTextOf(teamSpaceId) ?? "");
        try
        {
            return new TeamFolderOverviewViewModel(dictionaries, configuration.Threshold().Text(), true, allowed);
        }
        catch (ConfidenceThresholdInvalidException invalid)
        {
            return new TeamFolderOverviewViewModel(dictionaries, invalid.Text, false, allowed);
        }
    }

    private EditableDictionary Editable(TeamSpaceId teamSpaceId, DictionaryName name)
    {
        var text = Text(teamSpaceId, name);
        try
        {
            var dictionary = files.ReadDictionary(name, text);
            return new EditableDictionary(name.Value, dictionary.Field, dictionary.Values.Count, text);
        }
        catch (DictionaryNotReadableException)
        {
            return new EditableDictionary(name.Value, "", 0, text);
        }
    }

    private string Text(TeamSpaceId teamSpaceId, DictionaryName name)
    {
        try
        {
            return files.DictionaryText(teamSpaceId, name) ?? "";
        }
        catch (DictionaryNotReadableException)
        {
            return "";
        }
    }
}
