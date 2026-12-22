using System.Security.Cryptography;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// The repository checkout of Karim (<c>tests/Resources/reference/client-migration</c>), its client of acme-orders 2.4.1 written
/// once by the Kiota of the PATH, for orders.get and orders.create; each test works on its own copy.
/// </summary>
public sealed class CheckoutRepository : IAsyncLifetime
{
    internal static readonly string Reference = Path.Combine(CliRun.Workspace, "client-migration");

    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("foundry-checkout-");

    public async ValueTask InitializeAsync()
    {
        Copy(Path.Combine(Reference, "checkout"), Generated.FullName);
        Directory.CreateDirectory(Path.Combine(Generated.FullName, ".git"));
        using var portal = OrdersPortal.Serving(OrdersPortal.Contract("2.4.1"));
        var run = await CliRun.In(Generated.FullName, ClientGenerateTests.Variables(portal.Address, ClientGenerateTests.MachinePath()),
            "client", "generate", "acme-orders", "--lang", "csharp", "--ops", "orders.get,orders.create");
        Assert.True(run.ExitCode == 0, run.Described);
    }

    public ValueTask DisposeAsync()
    {
        root.Delete(recursive: true);
        return ValueTask.CompletedTask;
    }

    /// <summary>A copy of the repository, for one test.</summary>
    internal string Cloned()
    {
        var clone = Path.Combine(root.FullName, Guid.NewGuid().ToString("N"), "checkout");
        Copy(Generated.FullName, clone);
        Directory.CreateDirectory(Path.Combine(clone, ".git"));
        return clone;
    }

    /// <summary>What the repository holds: each folder, and each file with the hash of its content and the date it was written.</summary>
    internal static SortedDictionary<string, string> Fingerprint(string repository) => new(
        new DirectoryInfo(repository).EnumerateFileSystemInfos("*", SearchOption.AllDirectories).ToDictionary(
            entry => Path.GetRelativePath(repository, entry.FullName),
            entry => entry is FileInfo file ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file.FullName))) + " " + file.LastWriteTimeUtc.Ticks : "folder"), StringComparer.Ordinal);

    private DirectoryInfo Generated => new(Path.Combine(root.FullName, "generated"));

    private static void Copy(string from, string to)
    {
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(to, Path.GetRelativePath(from, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }
    }
}
