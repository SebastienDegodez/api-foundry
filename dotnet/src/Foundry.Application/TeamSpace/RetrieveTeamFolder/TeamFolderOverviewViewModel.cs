using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Read model: the dictionaries of a team space, in file-name order, its confidence threshold, written with two decimals,
/// and the repositories it allows (E5.3, §11 Isolation). A threshold <c>config.yaml</c> holds but that is not one is given
/// as written, marked not valid, so that it can be fixed. The Java <c>TeamFolderOverview</c>.
/// </summary>
public sealed record TeamFolderOverviewViewModel(
    ValueList<TeamFolderOverviewViewModel.EditableDictionary> Dictionaries,
    string ConfidenceThreshold,
    bool ConfidenceThresholdValid,
    ValueList<TeamFolderOverviewViewModel.AllowedRepository> Repositories)
{
    /// <summary>A dictionary: its file name, the field it targets, the number of its values and its text as it is now.</summary>
#pragma warning disable CA1711 // The Java name, kept: a dictionary of the team folder, not an IDictionary.
    public sealed record EditableDictionary(string Name, string Field, int Values, string Text);
#pragma warning restore CA1711

    /// <summary>A repository the team space allows, on its forge.</summary>
    public sealed record AllowedRepository(string Forge, string Name);
}
