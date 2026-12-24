namespace Foundry.Application.Access;

/// <summary>The team spaces where the person has a role, by name.</summary>
public sealed record MyTeamSpacesViewModel(IReadOnlyList<MyTeamSpaceViewModel> Spaces);

/// <summary>One team space, and whether the person may change it or only reads it.</summary>
public sealed record MyTeamSpaceViewModel(string Name, bool Changeable);
