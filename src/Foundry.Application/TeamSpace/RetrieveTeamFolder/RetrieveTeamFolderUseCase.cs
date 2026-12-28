using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using static Foundry.Application.TeamSpace.TeamFolderOverviewViewModel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="RetrieveTeamFolderQuery"/>: reads the team space's own folder only (§11 Isolation) and writes nothing.
/// A dictionary a generation cannot read is still listed, with no field and no value, and a threshold that is not one is
/// given as written, so that both can be fixed (E5.3). The repositories listed are those the team space reaches: named in
/// its settings and bound to it by an administrator (<see cref="ITeamRepositoryReads"/>).
/// While the repositories of the team spaces cannot be read, the whole answer is refused rather than given with none, which
/// would read as a team space that reaches no repository (A2.8).
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class RetrieveTeamFolderUseCase(
    ITeamFolderGateway teamFolder,
    ITeamFolderFilesGateway files,
    ITeamRepositoryReads reads,
    IUserAuthorization user)
{
    public async Task<TeamFolderOverviewViewModel> HandleAsync(RetrieveTeamFolderQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        var teamSpaceId = query.TeamSpaceId;
        var dictionaries = new List<EditableDictionary>();
        foreach (var name in await teamFolder.DictionariesAsync(teamSpaceId, cancellationToken))
        {
            dictionaries.Add(await EditableAsync(teamSpaceId, name, cancellationToken));
        }
        var settings = await reads.SettingsOfAsync(teamSpaceId, cancellationToken);
        var bound = await reads.BoundToAsync(teamSpaceId, cancellationToken);
        var allowed = settings.Names()
            .Where(name => settings.Reaches(name, bound))
            .Select(name => new AllowedRepository(name.Forge.Identifier, name.Value)).ToValueList();
        // Stryker disable once String : a text without a confidenceThreshold line reads Unset, as the empty text does
        var configuration = new ConfigurationText(await files.ConfigurationTextOfAsync(teamSpaceId, cancellationToken) ?? "");
        try
        {
            return new TeamFolderOverviewViewModel(dictionaries.ToValueList(), configuration.Threshold().Text(), true, allowed);
        }
        catch (ConfidenceThresholdInvalidException invalid)
        {
            return new TeamFolderOverviewViewModel(dictionaries.ToValueList(), invalid.Text, false, allowed);
        }
    }

    private async Task<EditableDictionary> EditableAsync(TeamSpaceId teamSpaceId, DictionaryName name, CancellationToken cancellationToken)
    {
        var text = await TextAsync(teamSpaceId, name, cancellationToken);
        try
        {
            var dictionary = await files.ReadDictionaryAsync(name, text, cancellationToken);
            return new EditableDictionary(name.Value, dictionary.Field, dictionary.Values.Count, text);
        }
        catch (DictionaryNotReadableException)
        {
            return new EditableDictionary(name.Value, "", 0, text);
        }
    }

    private async Task<string> TextAsync(TeamSpaceId teamSpaceId, DictionaryName name, CancellationToken cancellationToken)
    {
        try
        {
            return await files.DictionaryTextAsync(teamSpaceId, name, cancellationToken) ?? "";
        }
        catch (DictionaryNotReadableException)
        {
            return "";
        }
    }
}
