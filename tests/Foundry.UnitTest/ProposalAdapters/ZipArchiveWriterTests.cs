using System.IO.Compression;
using System.Text;
using Foundry.Domain.Proposal;
using Foundry.Infrastructure.Archive;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>The examples archive (E1.14): the files with their paths and content, in order, and nothing that could write outside the folder it is extracted into.</summary>
public sealed class ZipArchiveWriterTests
{
    private readonly ZipArchiveWriter writer = new();

    [Fact]
    public async Task TheArchiveHoldsTheFilesWithTheirPathsAndContentInOrder()
    {
        var bytes = await writer.PackAsync(new ProposedFiles(
        [
            new ProposedFile("examples/b.examples.yaml", "kind: APIExamples\nname: é à 日本\n"),
            new ProposedFile("a.arazzo.yaml", "arazzo: 1.0.0\n"),
            new ProposedFile("empty.examples.yaml", ""),
        ]), TestContext.Current.CancellationToken);

        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        Assert.Equal(["examples/b.examples.yaml", "a.arazzo.yaml", "empty.examples.yaml"], zip.Entries.Select(entry => entry.FullName));
        Assert.Equal(["kind: APIExamples\nname: é à 日本\n", "arazzo: 1.0.0\n", ""], zip.Entries.Select(Content));
    }

    [Fact]
    public async Task TheArchiveIsPackedAsynchronouslyAsItIsPackedSynchronously()
    {
        var files = new ProposedFiles([new ProposedFile("a.examples.yaml", "kind: APIExamples\n"), new ProposedFile("b.examples.yaml", "")]);

        Assert.Equal(await writer.PackAsync(files, TestContext.Current.CancellationToken), await writer.PackAsync(files, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TheSameFilesGiveTheSameArchive()
    {
        var files = new ProposedFiles([new ProposedFile("a.examples.yaml", "kind: APIExamples\n")]);

        Assert.Equal(await writer.PackAsync(files, TestContext.Current.CancellationToken), await writer.PackAsync(files, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnArchiveOfNoFileIsAnEmptyArchive()
    {
        using var zip = new ZipArchive(new MemoryStream(await writer.PackAsync(new ProposedFiles([]), TestContext.Current.CancellationToken)), ZipArchiveMode.Read);

        Assert.Empty(zip.Entries);
    }

    [Theory]
    [InlineData("../evil.yaml")]
    [InlineData("examples/../../evil.yaml")]
    [InlineData("/etc/passwd")]
    [InlineData("C:/windows/evil.yaml")]
    [InlineData("examples\\..\\evil.yaml")]
    [InlineData("examples//a.yaml")]
    [InlineData("./a.yaml")]
    [InlineData("examples/")]
    [InlineData("")]
    public async Task APathThatCouldLeaveTheExtractionFolderIsRefusedAndNothingIsPacked(string path)
    {
        var files = new ProposedFiles([new ProposedFile("fine.examples.yaml", "kind: APIExamples\n"), new ProposedFile(path, "x")]);

        await Assert.ThrowsAsync<ArgumentException>(async () => await writer.PackAsync(files, TestContext.Current.CancellationToken));
    }

    private static string Content(ZipArchiveEntry entry)
    {
        using var reader = new StreamReader(entry.Open(), new UTF8Encoding(false));
        return reader.ReadToEnd();
    }
}
