namespace Foundry.Application.TeamSpace;

/// <summary>What a member sees of a team space: the names of its dictionaries.</summary>
public sealed record ListDictionariesViewModel(IReadOnlyList<string> Names);
