namespace Foundry.Application.Access;

/// <summary>The team spaces where the person has a role, by identifier.</summary>
public sealed record MyTeamSpacesViewModel(IReadOnlyList<MyTeamSpaceViewModel> Spaces);

/// <summary>
/// One team space, by its identifier (<paramref name="Name"/>) and the name it is shown under, none when it was given none; whether
/// the person may change it or only reads it, and whether they administer it; then, the APIs they were given and may change all the
/// same, by name. None for who changes the whole space.
/// </summary>
public sealed record MyTeamSpaceViewModel(string Name, string? DisplayName, bool Changeable, bool Administered, IReadOnlyList<string> ChangeableApis);
