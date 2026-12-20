namespace Foundry.Domain.ClientGeneration;

/// <summary>
/// What the default branch of a repository holds at its root: the names of its files and folders, none for an empty
/// repository (EP-007 Q1). An SDK repository may only hold what a forge writes when it creates one: a README, a LICENSE and a
/// <c>.gitignore</c>; the initialisation never overwrites anything.
/// </summary>
public sealed class RepositoryRoot
{
    private static readonly string[] Starters = ["README", "LICENSE"];
    private const string GitIgnore = ".gitignore";

    private readonly IReadOnlyList<RootEntry> entries;

    public RepositoryRoot(IEnumerable<RootEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        this.entries = [.. entries];
    }

    public static RepositoryRoot Empty { get; } = new([]);

    /// <summary>Refused with <see cref="SdkRepositoryNotEmptyException"/>, naming each entry beyond the starter files, when one is.</summary>
    public void RequireOnlyStarterFiles()
    {
        var extra = entries.Where(entry => !Starter(entry)).Select(entry => entry.Name).ToArray();
        if (extra.Length > 0)
        {
            throw new SdkRepositoryNotEmptyException(extra);
        }
    }

    /// <summary><c>README</c> or <c>LICENSE</c>, with any extension and in any case, or exactly <c>.gitignore</c>; never a folder.</summary>
    private static bool Starter(RootEntry entry) =>
        !entry.Folder && (entry.Name == GitIgnore || Starters.Contains(Stem(entry.Name), StringComparer.OrdinalIgnoreCase));

    private static string Stem(string name) => name.Split('.')[0];
}
