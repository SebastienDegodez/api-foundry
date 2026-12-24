using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The services each team space declares in <c>.foundry/services.yaml</c> (#560, FR-303, Q1): names in file order, each
/// team space by its folder; a blank name or a repeated one left out; no file, a broken one or a folder not named as a team
/// space declares nothing.
/// </summary>
public sealed class FileSystemTeamServicesTest : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;

    [Fact]
    public async Task Reads_the_services_of_every_team_space_in_file_order_each_once()
    {
        Write("checkout-team", "services:\n  - checkout-service\n  - ' checkout-batch '\n  - checkout-service\n  - ''\n  - [not, a, text]\n");
        Write("billing-team", "services: [billing-service]\n");

        Assert.Equal(
            [
                new DeclaredService("billing-service", new TeamSpaceId("billing-team")),
                new DeclaredService("checkout-service", new TeamSpaceId("checkout-team")),
                new DeclaredService("checkout-batch", new TeamSpaceId("checkout-team")),
            ],
            await Services().DeclaredAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task No_file_a_broken_one_or_a_folder_not_named_as_a_team_space_declares_nothing()
    {
        Assert.Empty(await Services().DeclaredAsync(TestContext.Current.CancellationToken));

        Directory.CreateDirectory(Path.Combine(directory, "orders-team"));
        Write("claims-team", "services: [\n");
        Write("Not A Team", "services: [ghost-service]\n");

        Assert.Empty(await Services().DeclaredAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_directory_that_does_not_exist_declares_nothing()
    {
        Assert.Empty(await new FileSystemTeamServices(Path.Combine(directory, "missing")).DeclaredAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>FR-607: what no text for a partner may name, a team that declares nothing included.</summary>
    [Fact]
    public async Task Names_every_team_space_and_what_it_declares_and_the_teams_and_the_repositories_bound_to_them()
    {
        Directory.CreateDirectory(Path.Combine(directory, "orders-team"));
        Directory.CreateDirectory(Path.Combine(directory, "claims-team", ".foundry"));
        Write("checkout-team", "services: [checkout-service, checkout-batch]\n");

        var known = await Known();

        Assert.Equal(["checkout-team", "checkout-service", "checkout-batch", "claims-team", "orders-team", "ledger-team"], known!.Names);
        Assert.Equal([new RepositoryName(Forge.GitHub, "acme/ledger-contracts")], known.Repositories);
    }

    [Theory]
    [InlineData("services: [\n")]
    [InlineData("")]
    public async Task No_name_is_known_when_a_declaration_that_is_there_does_not_read(string content)
    {
        Write("checkout-team", "services: [checkout-service]\n");
        Write("claims-team", content);

        Assert.Null(await Known());
    }

    [Fact]
    public async Task No_name_is_known_when_the_team_spaces_cannot_be_listed_or_their_files_not_told_apart_from_missing()
    {
        Assert.Null(await Names(Path.Combine(directory, "missing")).KnownAsync(TestContext.Current.CancellationToken));

        // The « .foundry » folder leads to itself: the file system refuses to tell whether the declaration is there.
        Directory.CreateDirectory(Path.Combine(directory, "claims-team"));
        File.CreateSymbolicLink(Path.Combine(directory, "claims-team", ".foundry"), ".foundry");
        Assert.Null(await Known());
    }

    public void Dispose()
    {
        Directory.Delete(directory, recursive: true);
        GC.SuppressFinalize(this);
    }

    private ValueTask<KnownTeamNames?> Known() => Names(directory).KnownAsync(TestContext.Current.CancellationToken);

    private static TeamSpaceNames Names(string directory) => new(new FileSystemTeamServices(directory), new Bound());

    /// <summary>ledger-team, bound to one repository and to every one of an owner.</summary>
    private sealed class Bound : IInstanceBindings
    {
        public RepositoryOwners Owners() => new([To("acme/ledger-contracts"), To("ledger/*")]);

        private static TeamBinding To(string pattern) => new(new TeamSpaceId("ledger-team"), new RepositoryScope(Forge.GitHub, pattern));
    }

    private TeamSpaceServices Services() => new(new FileSystemTeamServices(directory));

    private void Write(string team, string content)
    {
        var folder = Path.Combine(directory, team, ".foundry");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "services.yaml"), content);
    }
}
