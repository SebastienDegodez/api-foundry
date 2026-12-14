using Foundry.Infrastructure.Stores;

namespace Foundry.UnitTest.Stores;

/// <summary>
/// What the stores share (§11 Isolation, §11 Scalability): a file is told regular only once its links lead to one, an
/// access gives up when another replica holds the file beyond the patience, and a replacement that fails leaves nothing
/// behind. Real temporary directories, no double.
/// </summary>
public sealed class StoreFilesTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("foundry-store-files-").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public void ALinkIsARegularFileOnlyWhenItsLinksEndOnOne()
    {
        File.WriteAllText(In("audits.json"), "{}");
        File.CreateSymbolicLink(In("kept"), In("audits.json"));
        File.CreateSymbolicLink(In("broken"), In("missing"));
        File.CreateSymbolicLink(In("chained"), In("broken"));
        File.CreateSymbolicLink(In("loop-a"), In("loop-b"));
        File.CreateSymbolicLink(In("loop-b"), In("loop-a"));

        Assert.True(StoreFiles.IsRegularFile(In("kept")));
        Assert.False(StoreFiles.IsRegularFile(In("broken")));
        Assert.False(StoreFiles.IsRegularFile(In("chained")));
        Assert.False(StoreFiles.IsRegularFile(In("loop-a")));
    }

    [Fact]
    public void AFileHeldByAnotherReplicaBeyondThePatienceIsRefused()
    {
        using var held = new FileStream(In("decisions.jsonl"), FileMode.Create, FileAccess.ReadWrite, FileShare.None);

        Assert.Throws<IOException>(() => StoreFiles.Open(In("decisions.jsonl"), FileMode.Open, FileAccess.Read, FileShare.Read, TimeSpan.Zero));
    }

    [Fact]
    public void AReplacementThatFailsLeavesNoTemporaryFileBehind()
    {
        Directory.CreateDirectory(In("audits.json"));

        Assert.ThrowsAny<IOException>(() => StoreFiles.Replace(In("audits.json"), [1, 2, 3]));
        Assert.Equal([In("audits.json")], Directory.GetFileSystemEntries(directory));
    }

    [Fact]
    public async Task AFileHeldByAnotherReplicaBeyondThePatienceIsRefusedAsync()
    {
        using var held = new FileStream(In("decisions.jsonl"), FileMode.Create, FileAccess.ReadWrite, FileShare.None);

        await Assert.ThrowsAsync<IOException>(() => StoreFiles.OpenAsync(In("decisions.jsonl"), FileMode.Open, FileAccess.Read, FileShare.Read, TestContext.Current.CancellationToken, TimeSpan.Zero));
    }

    [Fact]
    public async Task AReplacementThatFailsAsyncLeavesNoTemporaryFileBehind()
    {
        Directory.CreateDirectory(In("audits.json"));

        await Assert.ThrowsAnyAsync<IOException>(() => StoreFiles.ReplaceAsync(In("audits.json"), [1, 2, 3], TestContext.Current.CancellationToken));
        Assert.Equal([In("audits.json")], Directory.GetFileSystemEntries(directory));
    }

    [Fact]
    public void ForgettingAFileReleasesItsGateAndTheNextAccessGetsANewOne()
    {
        var file = In("decisions.jsonl");
        var gate = StoreFiles.InProcess(file);

        StoreFiles.Forget(file);

        Assert.NotSame(gate, StoreFiles.InProcess(file));
    }

    private string In(string name) => Path.Combine(directory, name);
}
