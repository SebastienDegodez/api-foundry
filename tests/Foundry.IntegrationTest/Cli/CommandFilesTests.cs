using Foundry.Cli;

namespace Foundry.IntegrationTest.Cli;

/// <summary>The files the Foundry instance commands read and write, from the working directory.</summary>
public sealed class CommandFilesTests : IDisposable
{
    private readonly string work = Directory.CreateTempSubdirectory("foundry-files-").FullName;

    public void Dispose() => Directory.Delete(work, true);

    [Fact]
    public void Files_are_read_and_written_where_the_person_said()
    {
        var files = new CommandFiles(work);
        files.WriteBytes("out.bin", [1, 2, 3]);

        Assert.Equal(new byte[] { 1, 2, 3 }, files.ReadBytes("out.bin"));
        Assert.Equal("missing.txt", Assert.Throws<CommandFileRefusedException>(() => files.ReadText("missing.txt")).Message);
    }

    [Fact]
    public void A_file_that_is_not_utf8_is_refused_as_text()
    {
        File.WriteAllBytes(Path.Combine(work, "bad.txt"), [0xC3, 0x28]);

        Assert.Throws<CommandFileRefusedException>(() => new CommandFiles(work).ReadText("bad.txt"));
    }

    [Fact]
    public void A_file_is_sent_under_its_own_name()
    {
        Directory.CreateDirectory(Path.Combine(work, "contracts"));
        File.WriteAllBytes(Path.Combine(work, "contracts", "pets.yaml"), [1, 2]);

        var sent = new CommandFiles(work).Sent("contracts/pets.yaml");

        Assert.Equal("pets.yaml", sent.Name);
        Assert.Equal(new byte[] { 1, 2 }, sent.Content);
    }

    [Theory]
    [InlineData("a/b.yaml", true)]
    [InlineData("../b.yaml", false)]
    [InlineData("a/../../b.yaml", false)]
    [InlineData(".", false)]
    public void A_file_name_that_leaves_the_directory_has_no_place(string file, bool inside) =>
        Assert.Equal(inside, new CommandFiles(work).Under(null, file) is not null);

    [Theory]
    [InlineData("a/b/c.yaml", "c.yaml")]
    [InlineData("c.yaml", "c.yaml")]
    [InlineData("/", "null")]
    public void The_file_name_is_the_last_segment(string file, string expected) => Assert.Equal(expected, CommandFiles.FileName(file));
}
