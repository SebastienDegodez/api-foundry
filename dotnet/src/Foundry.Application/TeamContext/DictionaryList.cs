namespace Foundry.Application.TeamContext;

/// <summary>Read model: the names of the dictionaries of one team space.</summary>
public sealed record DictionaryList(IReadOnlyList<string> Names);
