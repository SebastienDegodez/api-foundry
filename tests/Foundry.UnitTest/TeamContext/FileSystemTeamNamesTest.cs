using System.Text;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The names Team context knows, which no text for a partner may hold (FR-607): the team spaces, the services they declare, the
/// repositories bound to them or named in their settings. A file that is there and does not read leaves them all unknown, and is
/// told to the operator once for each state.
/// </summary>
public sealed class FileSystemTeamNamesTest : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("team-names").FullName;
    private readonly List<string> told = [];
    private readonly TeamSpaceNames names;

    public FileSystemTeamNamesTest()
    {
        names = Names(directory);
    }

    [Fact]
    public async Task Names_every_team_space_its_services_and_the_repositories_of_its_settings_and_of_the_bindings()
    {
        Directory.CreateDirectory(Path.Combine(directory, "orders-team"));
        Directory.CreateDirectory(Path.Combine(directory, "claims-team", ".foundry"));
        Directory.CreateDirectory(Path.Combine(directory, "Not A Team"));
        Write("checkout-team", "services:\n  - checkout-service\n  - name: checkout-batch\n");
        Write("checkout-team", "repositories:\n  github: [acme/checkout-contracts, 'acme/*']\n", "config.yaml");

        var known = await KnownAsync();

        Assert.Equal(["checkout-team", "checkout-service", "checkout-batch", "claims-team", "orders-team", "ledger-team"], known!.Names);
        Assert.Equal([new RepositoryName(Forge.GitHub, "acme/checkout-contracts"), new RepositoryName(Forge.GitHub, "acme/ledger-contracts")], known.Repositories);
        Assert.Empty(told);
    }

    [Theory]
    [InlineData("")]
    [InlineData("# services:\n#   - none yet\n")]
    [InlineData("services:\n")]
    public async Task A_file_that_declares_nothing_yet_names_nothing(string content)
    {
        Write("checkout-team", "services: [checkout-service]\n");
        Write("claims-team", content);
        Write("claims-team", content, "config.yaml");

        Assert.Equal(["checkout-team", "checkout-service", "claims-team", "ledger-team"], (await KnownAsync())!.Names);
        Assert.Empty(told);
    }

    /// <summary>As Kubernetes mounts a ConfigMap: each file a link to one of the folder « ..data », itself a link.</summary>
    [Fact]
    public async Task A_link_that_stays_in_the_team_space_is_read()
    {
        Write("checkout-team", "\uFEFFservices: [checkout-service]\n", "..2026_12_24/services.yaml");
        File.CreateSymbolicLink(FileOf("checkout-team", "..data"), "..2026_12_24");
        File.CreateSymbolicLink(FileOf("checkout-team", "services.yaml"), "..data/services.yaml");

        Assert.Equal(["checkout-team", "checkout-service", "ledger-team"], (await KnownAsync())!.Names);
        Assert.Equal("checkout-service", Assert.Single(await new FileSystemTeamServices(directory).DeclaredAsync(Token)).Service);
    }

    [Theory]
    [InlineData("services.yaml", "services: [\n")]
    [InlineData("services.yaml", "services: &all [a]\nothers: *all\n")]
    [InlineData("config.yaml", "repositories: [\n")]
    public async Task A_file_that_does_not_read_leaves_every_name_unknown_and_is_told_once_for_each_state(string file, string content)
    {
        Write("checkout-team", "services: [checkout-service]\n");
        Write("claims-team", content, file);

        Assert.Null(await KnownAsync());
        Assert.Null(await KnownAsync());
        Assert.Contains(FileOf("claims-team", file), Assert.Single(told), StringComparison.Ordinal);

        // Mended, then broken again as before: told again.
        Write("claims-team", "{}", file);
        Assert.NotNull(await KnownAsync());
        Write("claims-team", content, file);
        Assert.Null(await KnownAsync());
        Assert.Equal(2, told.Count);
    }

    [Fact]
    public async Task A_file_that_is_no_text_of_its_team_space_leaves_every_name_unknown_and_each_is_told()
    {
        File.WriteAllText(Path.Combine(directory, "elsewhere.yaml"), "services: [ghost-service]\n");
        Link("claims-team", "services.yaml", "../../elsewhere.yaml");
        Link("claims-team", "config.yaml", "../../elsewhere.yaml");
        Link("ledger-team", "services.yaml", "nowhere.yaml");
        Directory.CreateDirectory(FileOf("orders-team", "services.yaml"));
        Write("stock-team", new string('#', (int)DeclarationFiles.Largest + 1));
        File.WriteAllBytes(FileOf("stock-team", "config.yaml"), Encoding.Latin1.GetBytes("prLanguage: é"));

        Assert.Null(await KnownAsync());

        Assert.Equal(6, told.Count);
        Assert.Empty(await new FileSystemTeamServices(directory).DeclaredAsync(Token));
    }

    [Fact]
    public async Task A_file_of_the_largest_size_is_read()
    {
        const string declared = "services: [checkout-service]\n#";
        Write("checkout-team", declared + new string('#', (int)DeclarationFiles.Largest - declared.Length));

        Assert.Contains("checkout-service", (await KnownAsync())!.Names);
    }

    [Fact]
    public async Task No_name_is_known_when_the_team_spaces_cannot_be_listed_or_their_files_not_told_apart_from_missing()
    {
        Assert.Null(await Names(Path.Combine(directory, "missing")).KnownAsync(Token));
        Assert.Contains(Path.Combine(directory, "missing"), Assert.Single(told), StringComparison.Ordinal);

        // The « .foundry » folder leads to itself: the file system refuses to tell whether the declaration is there.
        Directory.CreateDirectory(Path.Combine(directory, "claims-team"));
        File.CreateSymbolicLink(Path.Combine(directory, "claims-team", ".foundry"), ".foundry");
        Assert.Null(await KnownAsync());
    }

    public void Dispose()
    {
        Directory.Delete(directory, recursive: true);
        GC.SuppressFinalize(this);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private ValueTask<KnownTeamNames?> KnownAsync() => names.KnownAsync(Token);

    private TeamSpaceNames Names(string teamSpaces) => new(new FileSystemTeamNames(teamSpaces, told.Add), new Bound());

    private string FileOf(string team, string file) => Path.Combine(directory, team, ".foundry", file);

    private void Write(string team, string content, string file = "services.yaml")
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FileOf(team, file))!);
        File.WriteAllText(FileOf(team, file), content);
    }

    private void Link(string team, string file, string target)
    {
        Directory.CreateDirectory(Path.Combine(directory, team, ".foundry"));
        File.CreateSymbolicLink(FileOf(team, file), target);
    }

    /// <summary>ledger-team, bound to one repository and to every one of an owner.</summary>
    private sealed class Bound : IInstanceBindings
    {
        public RepositoryOwners Owners() => new([To("acme/ledger-contracts"), To("ledger/*")]);

        private static TeamBinding To(string pattern) => new(new TeamSpaceId("ledger-team"), new RepositoryScope(Forge.GitHub, pattern));
    }
}
