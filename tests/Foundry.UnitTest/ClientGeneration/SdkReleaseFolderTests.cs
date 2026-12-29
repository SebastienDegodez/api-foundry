using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.FoundryInstances;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>What a working copy tells of the version of its SDK (EP-007): <see cref="SdkReleaseFolder"/>, <see cref="SdkReleaseHeld"/>; and what is written of a contract: <see cref="Escaped"/>, the page of its changes.</summary>
public sealed class SdkReleaseFolderTests : IDisposable
{
    private static readonly SdkProject Project = SdkProject.Of(new SdkTarget(new ApiName("acme-payments"), ClientLanguage.CSharp));

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sdk-release-folder-").FullName;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    // MSBuild reads that file with the project: a version written beside it would replace the team's.
    [Theory]
    [InlineData("Directory.Build.props", "<Project><PropertyGroup><VersionPrefix>3.0.0</VersionPrefix></PropertyGroup></Project>", null)]
    [InlineData("src/Directory.Build.props", "<Project><PropertyGroup><Version>3.0.0</Version></PropertyGroup></Project>", null)]
    [InlineData("Directory.Build.props", "<Project><PropertyGroup><Nullable>enable</Nullable></PropertyGroup></Project>", "1.0.0")]
    [InlineData("Directory.Build.targets", "<Project><PropertyGroup><Version>3.0.0</Version></PropertyGroup></Project>", null)]
    [InlineData("Directory.Build.props", "<Project><Import Project=\"version.props\" /></Project>", null)]
    [InlineData("Directory.Build.props", "<Project><ItemGroup><PackageReference Include=\"MinVer\" /></ItemGroup></Project>", null)]
    [InlineData("Directory.Packages.props", "<Project><ItemGroup><GlobalPackageReference Include=\"Nerdbank.GitVersioning\" Version=\"3\" /></ItemGroup></Project>", null)]
    [InlineData("Directory.Packages.props", "<Project><ItemGroup><PackageVersion Include=\"x\" Version=\"3\" /></ItemGroup></Project>", "1.0.0")]
    public async Task A_version_shared_above_the_project_is_the_teams(string file, string props, string? version)
    {
        Write("main/" + Project.File, "<Project><PropertyGroup><Nullable>enable</Nullable></PropertyGroup></Project>");
        Write("main/" + file, props);

        Assert.Equal(version, (await VersionsAsync(null)).Current?.Value);
    }

    [Theory]
    [InlineData("1.4.0", null)]
    [InlineData("1.5.0", "1.5.0")]
    [InlineData("1.3.0", "1.3.0")]
    public async Task The_version_of_the_pull_request_is_the_teams_when_it_is_not_the_one_written(string proposed, string? chosen)
    {
        Write("main/" + Project.File, Stating("1.3.0"));
        Write("open/" + Project.File, Stating(proposed));
        Write("open/" + SdkManifestJson.Path, """{"release":{"version":"1.4.0","entry":["Contrat"]}}""");

        Assert.Equal(("1.3.0", chosen), (await VersionsAsync("open")) is var versions ? (versions.Current?.Value, versions.Chosen?.Version.Value) : default);
    }

    [Theory]
    [InlineData("a", true)]
    [InlineData("b", false)]
    public async Task The_team_chose_for_the_contract_the_pull_request_was_generated_from(string commit, bool same)
    {
        Write("main/" + Project.File, Stating("1.3.0"));
        Write("open/" + Project.File, Stating("1.3.1"));
        Write("open/" + SdkManifestJson.Path, """{"source":{"commit":"a"},"release":{"version":"1.4.0","entry":["Contrat"]}}""");

        Assert.Equal(same, (await VersionsAsync("open", commit)).Chosen?.ForThisContract);
    }

    // Written again beside the property the team moved it to, it would replace theirs.
    [Theory]
    [InlineData("""{"release":{"version":"1.4.0","entry":["Contrat"]}}""", null)]
    [InlineData("{}", "1.0.0")]
    public async Task A_version_the_team_took_out_of_the_project_on_the_pull_request_is_the_teams(string manifest, string? version)
    {
        const string None = "<Project><PropertyGroup><A>1</A></PropertyGroup></Project>";
        Write("main/" + Project.File, None);
        Write("open/" + Project.File, None);
        Write("open/" + SdkManifestJson.Path, manifest);

        var versions = await VersionsAsync("open");
        Assert.Equal((version, null), (versions.Current?.Value, versions.Chosen));
    }

    [Fact]
    public async Task A_version_the_team_moved_out_of_the_project_on_the_pull_request_is_the_teams()
    {
        Write("main/" + Project.File, Stating("1.3.0"));
        Write("open/" + Project.File, Stating("$(Ours)"));

        Assert.Null((await VersionsAsync("open")).Current);
    }

    // The branch still tells the release the main branch merged: it holds none of its own.
    [Fact]
    public async Task The_release_of_the_main_branch_is_not_the_one_of_the_pull_request()
    {
        const string Manifest = """{"release":{"version":"1.4.0","entry":["Contrat"]}}""";
        Write("main/" + SdkManifestJson.Path, Manifest);
        Write("open/" + SdkManifestJson.Path, Manifest);
        var copy = new SdkWorkingCopy(Path.Combine(folder, "main"), Path.Combine(folder, "open"));

        Assert.Null(await SdkReleaseHeld.ReadAsync(copy, Token));
        Write("open/" + SdkManifestJson.Path, Manifest.Replace("1.4.0", "1.5.0", StringComparison.Ordinal));
        Assert.Equal("1.5.0", (await SdkReleaseHeld.ReadAsync(copy, Token))?.Version);
    }

    [Theory]
    [InlineData("refunds.list", "`refunds.list`")]
    [InlineData("a`b``c", "```a`b``c```")]
    [InlineData("`", "`` ` ``")]
    [InlineData("a\r\n## b\u2028c", "`a  ## b c`")]
    [InlineData("a\u202Eb\u200Bc", "`abc`")]
    [InlineData("a\U000E0041😀", "`a😀`")]
    [InlineData(" \t", "`?`")]
    public void What_a_contract_declares_stays_in_its_code_span(string text, string written) => Assert.Equal(written, Escaped.Code(text));

    [Theory]
    [InlineData("https://foundry.acme.example/", "https://foundry.acme.example/#changes/Order%20API%2F2")]
    [InlineData("https://person:secret@acme.example/foundry(1)", "https://acme.example/foundry%281%29/#changes/Order%20API%2F2")]
    public void The_page_of_the_changes_of_an_API_holds_no_credential(string address, string page)
    {
        using var foundry = FoundryInstance.At(address, null, null, "fr", new CommandFiles(folder));

        Assert.Equal(page, foundry.ChangesPageOf("Order API/2"));
    }

    private Task<SdkVersions> VersionsAsync(string? proposed, string commit = "b") =>
        ClientGenerationModule.ReleasesOf(new SdkWorkingCopy(Path.Combine(folder, "main"), proposed is null ? null : Path.Combine(folder, proposed))).VersionsAsync(Project, commit, Token);

    private static string Stating(string version) => "<Project><PropertyGroup><Version>" + version + "</Version></PropertyGroup></Project>";

    private void Write(string path, string content)
    {
        var place = Path.Combine(folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(place)!);
        File.WriteAllText(place, content);
    }
}
