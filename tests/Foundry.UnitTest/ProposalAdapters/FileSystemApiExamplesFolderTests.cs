using Foundry.Infrastructure.ApiExamples;

namespace Foundry.UnitTest.ProposalAdapters;

/// <summary>
/// The files of the folder of the API's examples file (#624), as the merge reads them: the APIExamples files of the API, and
/// the API's examples file itself, so that the merge never takes a file that exists for a new one.
/// </summary>
public sealed class FileSystemApiExamplesFolderTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("foundry-api-folder-").FullName;

    [Fact]
    public async Task The_yaml_files_of_the_folder_are_read_in_path_order_and_the_others_left_out()
    {
        await Write("pastry.examples.yaml", "kind: APIExamples\n");
        await Write("metadata.yml", "kind: APIMetadata\n");
        await Write("README.md", "# Pastry\n");

        var files = await new FileSystemApiExamplesFolder().ReadAsync(Path.Combine(folder, "pastry.examples.yaml"), TestContext.Current.CancellationToken);

        Assert.Equal([In("metadata.yml"), In("pastry.examples.yaml")], files.Select(file => file.Path));
        Assert.Equal("kind: APIExamples\n", files[1].Content);
    }

    [Fact]
    public async Task The_apis_examples_file_is_read_whatever_its_extension_so_that_its_lines_are_kept()
    {
        await Write("pastry.examples.YAML", "kind: APIExamples\n");
        await Write("other.yaml", "kind: APIExamples\n");

        var files = await new FileSystemApiExamplesFolder().ReadAsync(In("pastry.examples.YAML"), TestContext.Current.CancellationToken);

        Assert.Contains(files, file => file.Path == In("pastry.examples.YAML") && file.Content == "kind: APIExamples\n");
        Assert.Contains(files, file => file.Path == In("other.yaml"));
    }

    [Fact]
    public async Task A_folder_that_does_not_exist_yet_has_no_file()
    {
        var files = await new FileSystemApiExamplesFolder().ReadAsync(Path.Combine(folder, "apis", "pastry", "pastry.examples.yaml"), TestContext.Current.CancellationToken);

        Assert.Empty(files);
    }

    private string In(string name) => Path.Combine(folder, name);

    private Task Write(string name, string content) => File.WriteAllTextAsync(In(name), content, TestContext.Current.CancellationToken);

    public void Dispose() => Directory.Delete(folder, recursive: true);
}
