namespace Foundry.Infrastructure.ClientGeneration;

/// <summary>
/// The folder a migration is analysed in (FR-505), out of the consumer's repository, which is only read: a copy of the
/// repository, where the build writes its <c>bin</c> and <c>obj</c>; a folder where Kiota writes the client of the version aimed
/// at; the reports of the compiler. Removed with everything in it when the analysis ends, however it ends; what a run killed
/// outright left is removed by the next one. It is made in the person's own data folder rather than in the shared temporary one,
/// as a build reads the settings of every folder above its project (<c>Directory.Build.props</c>, <c>nuget.config</c>), which
/// another user could leave there.
/// </summary>
internal sealed class MigrationWorkspace : IDisposable
{
    /// <summary>The file a run keeps locked in its workspace for as long as it lives: the system releases it, even of a run killed.</summary>
    public const string InUse = "in-use";

    private static readonly string[] NeverCopied = [".git", ".vs", "node_modules"];
    private static readonly string[] Built = ["bin", "obj"];

    private readonly DirectoryInfo root;
    private readonly FileStream used;

    private MigrationWorkspace(DirectoryInfo root, FileStream used)
    {
        this.root = root;
        this.used = used;
    }

    /// <summary>Where the workspaces are made: <c>foundry/migrations</c> in the person's data folder, else in the temporary one.</summary>
    public static string Place => Path.Combine(DataFolder(), "foundry", "migrations");

    /// <summary>The start of the name of the workspaces of this machine: only it can tell which of them a run still uses.</summary>
    public static string OfThisMachine => Environment.MachineName + "-";

    /// <summary>The copy of the repository.</summary>
    public string Repository => Path.Combine(root.FullName, "repository");

    /// <summary>A folder Kiota writes the client in, as in a repository.</summary>
    public string Client => Path.Combine(root.FullName, "client");

    /// <summary>
    /// A new workspace for this repository, in this place, once those no run uses any more are removed from it; refused when the
    /// repository holds the place of the workspaces, as nothing is written in it.
    /// </summary>
    public static MigrationWorkspace For(string repository, string place)
    {
        if (IsIn(Path.GetFullPath(place), repository))
        {
            throw new IOException("the repository " + repository + " holds " + place + ", where Foundry compiles");
        }
        var folder = Path.Combine(place, OfThisMachine + Guid.NewGuid().ToString("N"));
        var made = OperatingSystem.IsWindows() ? Directory.CreateDirectory(folder) : Directory.CreateDirectory(folder, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var workspace = new MigrationWorkspace(made, Locked(made));
        Directory.CreateDirectory(workspace.Client);
        workspace.RemoveStale();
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
    /// none reads. A link is copied as what it leads to, in the repository or out of it, so that nothing written in the copy
    /// reaches it; not one that leads to a folder it is in, nor to one that holds the workspaces. A file that cannot be read is
    /// left out. Answers the folders that cannot be listed.
    /// </summary>
    public IReadOnlyList<string> Copy(string repository, CancellationToken cancellationToken)
    {
        var closed = new List<string>();
        Copy(new DirectoryInfo(repository), Repository, [root.FullName], closed, cancellationToken);
        return closed;
    }

    /// <summary>A file of this workspace written with this text.</summary>
    public string Written(string name, string text)
    {
        var file = Path.Combine(root.FullName, name);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
        return file;
    }

    /// <summary>A new empty folder of this workspace.</summary>
    public string Folder(string name) => root.CreateSubdirectory(name).FullName;

    public void Dispose()
    {
        used.Dispose();
        Remove(root);
    }

    /// <summary>
    /// The lock of a workspace, taken before it has its name: a workspace is never seen with the lock of a run that does not
    /// hold it yet.
    /// </summary>
    private static FileStream Locked(DirectoryInfo made)
    {
        var file = Path.Combine(made.FullName, InUse);
        var stream = new FileStream(file + ".new", FileMode.CreateNew, FileAccess.ReadWrite, FileShare.Delete);
        File.Move(file + ".new", file);
        return stream;
    }

    /// <summary>
    /// Removes the workspaces of this machine whose run ended without doing so: those whose lock nobody holds. One without a
    /// lock, or a link, is left; so is everything where the files of this place cannot be locked, which its own lock tells.
    /// </summary>
    private void RemoveStale()
    {
        if (IsHeld(root))
        {
            root.Parent!.EnumerateDirectories(OfThisMachine + "*").Where(other => other.LinkTarget is null && File.Exists(Path.Combine(other.FullName, InUse)) && !IsHeld(other)).ToList().ForEach(Remove);
        }
    }

    /// <summary>Whether a run holds this workspace; so it is said when it cannot be known.</summary>
    private static bool IsHeld(DirectoryInfo workspace)
    {
        try
        {
            using var taken = new FileStream(Path.Combine(workspace.FullName, InUse), FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            return false;
        }
        catch (Exception held) when (held is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    /// <summary>Removes a workspace, its lock last, without following a link; what cannot be removed is left to the next run.</summary>
    private static void Remove(DirectoryInfo workspace)
    {
        try
        {
            workspace.GetDirectories().ToList().ForEach(folder => folder.Delete(recursive: true));
            workspace.Delete(recursive: true);
        }
        catch (Exception left) when (left is IOException or UnauthorizedAccessException)
        {
            // Already removed, or still written in by a tool that outlived its run.
        }
    }

    private static void Copy(DirectoryInfo from, string to, IReadOnlyList<string> above, List<string> closed, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Directory.CreateDirectory(to);
        IReadOnlyList<string> chain = [.. above, from.FullName];
        var entries = Entries(from, closed);
        var project = entries.Any(entry => entry.Extension.EndsWith("proj", StringComparison.OrdinalIgnoreCase));
        foreach (var entry in entries.Where(entry => !NeverCopied.Contains(entry.Name) && !(project && Built.Contains(entry.Name))))
        {
            var target = Path.Combine(to, entry.Name);
            if (entry is FileInfo file)
            {
                Copy(file, target);
            }
            else if (Followed((DirectoryInfo)entry, chain) is { } folder)
            {
                Copy(folder, target, chain, closed, cancellationToken);
            }
        }
    }

    private static FileSystemInfo[] Entries(DirectoryInfo folder, List<string> closed)
    {
        try
        {
            return folder.GetFileSystemInfos();
        }
        catch (UnauthorizedAccessException)
        {
            closed.Add(folder.FullName);
            return [];
        }
    }

    /// <summary>
    /// Copies a file, or what a link leads to. A pipe, a socket or a device, which would never end, says it is empty, as an empty
    /// file does: an empty one is written without reading it.
    /// </summary>
    private static void Copy(FileInfo file, string target)
    {
        if ((file.LinkTarget is null ? file : file.ResolveLinkTarget(returnFinalTarget: true)) is not FileInfo { Exists: true } read)
        {
            return; // a link to nothing
        }
        if (read.Length == 0)
        {
            File.WriteAllBytes(target, []);
            return;
        }
        try
        {
            read.CopyTo(target);
            File.SetAttributes(target, File.GetAttributes(target) & ~FileAttributes.ReadOnly);
        }
        catch (UnauthorizedAccessException)
        {
            // Told if a project compiles it.
        }
    }

    /// <summary>The folder to copy: itself, or where the link leads when that holds neither the link nor the workspace.</summary>
    private static DirectoryInfo? Followed(DirectoryInfo folder, IReadOnlyList<string> chain)
    {
        if (folder.LinkTarget is null)
        {
            return folder;
        }
        return folder.ResolveLinkTarget(returnFinalTarget: true) is DirectoryInfo { Exists: true } target && !chain.Any(above => IsIn(above, target.FullName)) ? target : null;
    }

    private static string DataFolder()
    {
        var data = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
        return data.Length == 0 ? Path.GetTempPath() : data;
    }
}
