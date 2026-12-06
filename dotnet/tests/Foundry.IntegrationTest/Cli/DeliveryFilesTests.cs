using Foundry.Application.Proposal;
using Foundry.Cli;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// <c>--out files</c> writes nothing unless every path stays in the output directory; <c>--out zip</c> writes the archive;
/// a team space folder is named after its team space. Ports OutputFormatTest.java.
/// </summary>
public sealed class DeliveryFilesTests : IDisposable
{
    private readonly string workspace = Directory.CreateTempSubdirectory("foundry-delivery-files-").FullName;

    [Fact]
    public void A_path_leaving_the_output_directory_stops_the_write_before_any_file()
    {
        var output = Path.Combine(workspace, "build");
        var export = new DeliveryExportViewModel(
            new ArchiveName("order-api-1.0-examples.zip"),
            new ValueList<ProposedFile>([new ProposedFile("examples/order-api-1.0.examples.yaml", "kind: APIExamples\n"), new ProposedFile("../escaped.yaml", "kind: APIExamples\n")]),
            []);

        Assert.Throws<FileRefusedException>(() => new DeliveryFiles(output).Write(OutputFormat.Files, export));

        Assert.False(File.Exists(Path.Combine(output, "examples", "order-api-1.0.examples.yaml")), "no file is written");
        Assert.False(File.Exists(Path.Combine(workspace, "escaped.yaml")), "nothing leaves the output directory");
    }

    [Fact]
    public void The_archive_is_written_under_its_name_and_the_files_at_their_repository_path()
    {
        var export = new DeliveryExportViewModel(new ArchiveName("a-examples.zip"), new ValueList<ProposedFile>([new ProposedFile("examples/a.examples.yaml", "kind: APIExamples\n")]), [1, 2, 3]);
        var output = Path.Combine(workspace, "build");

        var zip = new DeliveryFiles(output).Write(OutputFormat.Zip, export);
        var files = new DeliveryFiles(output).Write(OutputFormat.Files, export);

        Assert.Equal([Path.Combine(output, "a-examples.zip")], zip);
        Assert.Equal([1, 2, 3], File.ReadAllBytes(zip[0]));
        Assert.Equal([Path.Combine(output, "examples", "a.examples.yaml")], files);
        Assert.Equal("kind: APIExamples\n", File.ReadAllText(files[0]));
    }

    [Theory]
    [InlineData("payments-team", "payments-team")]
    [InlineData("teams/payments-team/", "payments-team")]
    [InlineData("../payments-team", "payments-team")]
    public void A_folder_named_after_a_team_space_is_that_team_space(string folder, string name)
    {
        var teamSpace = TeamSpaceFolder.Of(folder, workspace);

        Assert.Equal(name, teamSpace.TeamSpace.Value);
        Assert.Equal(Path.GetDirectoryName(Path.GetFullPath(folder, workspace).TrimEnd('/')), teamSpace.Directory);
    }

    [Theory]
    [InlineData("Order API")]
    [InlineData("Payments")]
    [InlineData("/")]
    public void A_folder_not_named_after_a_team_space_is_a_usage_error(string folder) =>
        Assert.Throws<UsageRefusedException>(() => TeamSpaceFolder.Of(folder, workspace));

    public void Dispose() => Directory.Delete(workspace, recursive: true);
}
