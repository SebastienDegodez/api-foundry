namespace Foundry.UnitTest.OpenApi;

/// <summary>
/// The reference files of the Java tree, read where they are (linked, never copied): the repository root is found from the
/// test binaries, as the Java tests find their resources on the class path.
/// </summary>
internal static class RepositoryFiles
{
    private static readonly Lazy<string> RootDirectory = new(FindRoot);

    public static string Root => RootDirectory.Value;

    public static string Path(string relative) => System.IO.Path.Combine(Root, relative);

    public static string Read(string relative) => File.ReadAllText(Path(relative));

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(System.IO.Path.Combine(directory.FullName, "AGENTS.md")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root (AGENTS.md) is not above " + AppContext.BaseDirectory);
    }
}
