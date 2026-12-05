namespace Foundry.Application.TeamContext;

/// <summary>Handles <see cref="ListDictionaries"/>: reads the team space's own folder only.</summary>
public sealed class ListDictionariesHandler(ITeamFolder teamFolder)
{
    public DictionaryList Handle(ListDictionaries query) =>
        new([.. teamFolder.Dictionaries(query.TeamSpaceId).Select(name => name.Value)]);
}
