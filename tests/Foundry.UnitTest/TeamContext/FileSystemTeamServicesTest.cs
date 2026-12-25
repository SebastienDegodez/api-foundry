using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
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
        Write("checkout-team", "services:\n  - checkout-service\n  - ' checkout-batch '\n  - checkout-service\n  - ''\n  - [not, a, text]\n  - name: checkout-jobs\n    owner: checkout-team\n  - owner: checkout-team\n");
        Write("billing-team", "services: [billing-service]\n");

        Assert.Equal(
            [
                new DeclaredService("billing-service", new TeamSpaceId("billing-team")),
                new DeclaredService("checkout-service", new TeamSpaceId("checkout-team")),
                new DeclaredService("checkout-batch", new TeamSpaceId("checkout-team")),
                new DeclaredService("checkout-jobs", new TeamSpaceId("checkout-team")),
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

    public void Dispose()
    {
        Directory.Delete(directory, recursive: true);
        GC.SuppressFinalize(this);
    }

    private TeamSpaceServices Services() => new(new FileSystemTeamServices(directory));

    private void Write(string team, string content)
    {
        var folder = Path.Combine(directory, team, ".foundry");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "services.yaml"), content);
    }
}
