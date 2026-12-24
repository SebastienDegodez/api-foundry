using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>
/// The names of the company a text written by a team may hold and no partner may read (FR-607): its teams, its services, its
/// repositories, as Foundry knows them. One a partner reads in the open part of the API anyway tells nothing.
/// </summary>
public sealed class InternalNames
{
    private readonly HiddenWords words;

    private InternalNames(HiddenWords words)
    {
        this.words = words;
    }

    /// <summary>These teams, services and repositories, beside the names the partners read of the API.</summary>
    public static InternalNames Of(IEnumerable<string> names, IEnumerable<string> shown)
    {
        List<string> read = [.. shown];
        return new(HiddenWords.Of(names, read).But(read));
    }

    /// <summary>How a text may name this repository: whole, or by its last segment.</summary>
    public static IEnumerable<string> NamesOf(RepositoryName repository) => [repository.Value, repository.Value[(repository.Value.LastIndexOf('/') + 1)..]];

    /// <summary>Whether this text writes one of them.</summary>
    internal bool ToldBy(string text) => words.ToldBy(WrittenWords.Of(text));
}
