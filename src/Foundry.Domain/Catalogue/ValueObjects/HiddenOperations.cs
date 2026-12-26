using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Catalogue;

/// <summary>The operations hidden from the partners as a text names them (FR-602): by their path, or in words, by their <c>operationId</c> or their channel.</summary>
internal sealed class HiddenOperations
{
    private readonly IReadOnlyList<HiddenPath> paths;
    private readonly HiddenWords names;

    private HiddenOperations(IEnumerable<HiddenPath> paths, HiddenWords names)
    {
        this.paths = [.. paths];
        this.names = names;
    }

    internal static HiddenOperations Of(IReadOnlyList<NamedOperation> hidden, IReadOnlyList<NamedOperation> shown)
    {
        List<PathTemplate> read = [.. PathsOf(shown).Select(PathTemplate.Of)];
        List<string> words = [.. shown.SelectMany(WordsOf)];
        return new(
            PathsOf(hidden).Select(key => HiddenPath.Of(key, read)),
            HiddenWords.Of(NameLetters.But(hidden.SelectMany(WordsOf), words), words));
    }

    /// <summary>The letters of the names of these operations, in words.</summary>
    internal IEnumerable<string> Letters => names.Letters;

    internal bool ToldBy(WrittenText written) => names.ToldBy(written.Words) || paths.Any(path => path.ToldBy(written));

    private static IEnumerable<OperationKey> PathsOf(IEnumerable<NamedOperation> operations) => operations.Select(operation => operation.Key).Where(PathTemplate.IsPath);

    /// <summary>The <c>operationId</c>, and the channel of an operation of an Events API, alone and after its direction.</summary>
    private static IEnumerable<string> WordsOf(NamedOperation operation) =>
        [.. operation.Id is { } id ? [id.Text] : (string[])[], .. PathTemplate.IsPath(operation.Key) ? [] : (string[])[operation.Key.Value, PathTemplate.AddressOf(operation.Key)]];
}

/// <summary>
/// The path of a hidden operation, and the shown ones that may stand around it. A path a shown operation has too tells the
/// hidden one beside its verb alone.
/// </summary>
internal sealed record HiddenPath(HiddenAddress Address, IReadOnlyList<PathTemplate> Shown)
{
    internal static HiddenPath Of(OperationKey key, IReadOnlyList<PathTemplate> shown)
    {
        var path = PathTemplate.Of(key);
        return new(new HiddenAddress(path, shown.Contains(path) ? PathTemplate.VerbOf(key) : null), [.. shown.Where(other => other.IsMorePreciseThan(path))]);
    }

    internal bool ToldBy(WrittenText written) =>
        written.Paths.Write(this) && (Address.Verb is null || written.Words.PlacesOf(NameLetters.Of(Address.Verb)).Any());
}

/// <summary>A path, and the verb a text must write too to tell the operation; none when the path alone tells it.</summary>
internal sealed record HiddenAddress(PathTemplate Path, string? Verb);
