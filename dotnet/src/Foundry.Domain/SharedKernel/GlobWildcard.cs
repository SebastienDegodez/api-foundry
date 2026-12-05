namespace Foundry.Domain.SharedKernel;

/// <summary>
/// The wildcards of a glob: <c>?</c> one character of a folder name, <c>*</c> any number of them, <c>**</c> any number
/// of characters across folders.
/// </summary>
internal sealed class GlobWildcard : IGlobToken
{
    private const char Separator = '/';

    private readonly bool crossesFolders;

    private GlobWildcard(bool repeats, bool crossesFolders)
    {
        Repeats = repeats;
        this.crossesFolders = crossesFolders;
    }

    public static GlobWildcard OneCharacter { get; } = new(false, false);

    public static GlobWildcard InFolder { get; } = new(true, false);

    public static GlobWildcard AcrossFolders { get; } = new(true, true);

    public bool Repeats { get; }

    public bool Accepts(char character) => crossesFolders || character != Separator;
}
