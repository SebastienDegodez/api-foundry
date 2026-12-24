namespace Foundry.Application.Access;

/// <summary>The team spaces where the person has a role, by name.</summary>
public sealed record MyTeamSpacesViewModel(IReadOnlyList<MyTeamSpaceViewModel> Spaces);

/// <summary>
/// One team space, and whether the person may change it or only reads it; then, the APIs they were given and may change all the
/// same, by name. None for who changes the whole space.
/// </summary>
public sealed record MyTeamSpaceViewModel(string Name, bool Changeable, IReadOnlyList<string> ChangeableApis);
