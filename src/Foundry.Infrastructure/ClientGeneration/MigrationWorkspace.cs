namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The folder a migration is analysed in (FR-505), out of the consumer's repository, which is only read: a copy of the
/// repository, where the build writes its <c>bin</c> and <c>obj</c>; a folder where Kiota writes the client of the version aimed
/// at; the reports of the compiler. Removed with everything in it when the analysis ends, however it ends. It is made in the
/// person's own data folder rather than in the shared temporary one, as a build reads the settings of every folder above its
/// project (<c>Directory.Build.props</c>, <c>nuget.config</c>), which another user could leave there.
/// </summary>
internal sealed class MigrationWorkspace : IDisposable
{
    private static readonly string[] NeverCopied = [".git", ".vs", "node_modules"];
    private static readonly string[] Built = ["bin", "obj"];

    private readonly DirectoryInfo root;

    private MigrationWorkspace(DirectoryInfo root)
    {
        this.root = root;
    }

    /// <summary>Where the workspaces are made: <c>foundry/migrations</c> in the person's data folder, else in the temporary one.</summary>
    public static string Place => Path.Combine(DataFolder(), "foundry", "migrations");

    /// <summary>The copy of the repository.</summary>
    public string Repository => Path.Combine(root.FullName, "repository");

    /// <summary>A folder Kiota writes the client in, as in a repository.</summary>
    public string Client => Path.Combine(root.FullName, "client");

    /// <summary>
    /// A new workspace for this repository; refused when the repository holds the place of the workspaces, as nothing is
    /// written in it.
    /// </summary>
    public static MigrationWorkspace For(string repository)
    {
        if (IsIn(Path.GetFullPath(Place), repository))
        {
            throw new IOException("the repository " + repository + " holds " + Place + ", where Foundry compiles");
        }
        var folder = Path.Combine(Place, Guid.NewGuid().ToString("N"));
        var made = OperatingSystem.IsWindows() ? Directory.CreateDirectory(folder) : Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var workspace = new MigrationWorkspace(made);
        Directory.CreateDirectory(workspace.Client);
        return workspace;
    }

    /// <summary>The repository this folder is in, the nearest one above it git knows; the folder itself without git.</summary>
    public static string RepositoryOf(string folder)
    {
        var current = new DirectoryInfo(Path.GetFullPath(folder));
        while (current is not null && !Path.Exists(Path.Combine(current.FullName, ".git")))
        {
            current = current.Parent;
        }
        return current?.FullName ?? Path.GetFullPath(folder);
    }

    /// <summary>Whether this path is that folder or in it.</summary>
    public static bool IsIn(string path, string folder)
    {
        var relative = Path.GetRelativePath(folder, path);
        return relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) && !Path.IsPathRooted(relative);
    }

    /// <summary>
    /// Copies the files of the repository, but what a build writes again (<c>bin</c> and <c>obj</c> beside a project) and what
    /// none reads. A link is copied as what it leads to, so that nothing written in the copy reaches the repository; a folder
    /// out of the repository is not followed.
    /// </summary>
    public void Copy(string repository, CancellationToken cancellationToken) => Copy(new DirectoryInfo(repository), Repository, repository, [], cancellationToken);

    /// <summary>A file of this workspace written with this text.</summary>
    public string Written(string name, string text)
    {
        var file = Path.Combine(root.FullName, name);
        File.WriteAllText(file, text);
        return file;
    }

    /// <summary>A new empty folder of this workspace.</summary>
    public string Folder(string name) => root.CreateSubdirectory(name).FullName;

    public void Dispose()
    {
        try
        {
            root.Delete(recursive: true);
        }
        catch (DirectoryNotFoundException)
        {
            // Already removed.
        }
    }

    private static void Copy(DirectoryInfo from, string to, string repository, IReadOnlyList<string> above, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Directory.CreateDirectory(to);
        IReadOnlyList<string> chain = [.. above, from.FullName];
        var entries = from.GetFileSystemInfos();
        var project = entries.Any(entry => entry.Extension.EndsWith("proj", StringComparison.OrdinalIgnoreCase));
        foreach (var entry in entries.Where(entry => !NeverCopied.Contains(entry.Name) && !(project && Built.Contains(entry.Name))))
        {
            var target = Path.Combine(to, entry.Name);
            if (entry is FileInfo file)
            {
                Copy(file, target);
            }
            else if (Followed((DirectoryInfo)entry, repository, chain) is { } folder)
            {
                Copy(folder, target, repository, chain, cancellationToken);
            }
        }
    }

    private static void Copy(FileInfo file, string target)
    {
        if (file.LinkTarget is not null && file.ResolveLinkTarget(returnFinalTarget: true) is not { Exists: true })
        {
            return; // a link to nothing
        }
        file.CopyTo(target);
        File.SetAttributes(target, File.GetAttributes(target) & ~FileAttributes.ReadOnly);
    }

    /// <summary>The folder to copy: itself, or where the link leads when that is in the repository and does not hold the link.</summary>
    private static DirectoryInfo? Followed(DirectoryInfo folder, string repository, IReadOnlyList<string> chain)
    {
        if (folder.LinkTarget is null)
        {
            return folder;
        }
        return folder.ResolveLinkTarget(returnFinalTarget: true) is DirectoryInfo { Exists: true } target && IsIn(target.FullName, repository) && !chain.Any(above => IsIn(above, target.FullName))
            ? target
            : null;
    }

    private static string DataFolder()
    {
        var data = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return data.Length == 0 ? Path.GetTempPath() : data;
    }
}
