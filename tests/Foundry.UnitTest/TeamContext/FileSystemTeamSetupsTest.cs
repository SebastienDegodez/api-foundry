using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.TeamContext;
using YamlDotNet.RepresentationModel;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The first launch recorded in the team space's <c>.foundry/config.yaml</c> (E5.6, PRD §10): read back, other keys kept,
/// the repository allowed and a seed written; a configuration written by hand, unreadable or reached through a link is
/// never overwritten (§11 Isolation); concurrent runs leave one whole file.
/// </summary>
public sealed class FileSystemTeamSetupsTest : IDisposable
{
    private static readonly TeamSpaceId Payments = new("payments-team");
    private static readonly RepositoryName OrderApi = new(Forge.GitHub, "payments/order-api");

    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;

    private string Foundry => Path.Combine(directory, "payments-team", ".foundry");

    [Fact]
    public async Task A_space_without_configuration_is_at_its_first_launch()
    {
        Assert.Equal(SetupState.FirstLaunch, await Setups().StateAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await Setups().SetupAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_configuration_written_by_hand_is_not_a_first_launch()
    {
        Write("config.yaml", "seed: 4211\n");

        Assert.Equal(SetupState.ConfiguredInRepository, await Setups().StateAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await Setups().SetupAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_first_launch_is_recorded_with_the_repository_allowed_and_a_seed_and_read_back()
    {
        var chosen = Setup(DeliveryChannel.PullRequests, MicrocksLink.Of("https://microcks.preprod.local", "foundry-reader"));

        await Setups().RecordAsync(Payments, chosen, TestContext.Current.CancellationToken);

        Assert.Equal(SetupState.SetUp, await Setups().StateAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(chosen, await Setups().SetupAsync(Payments, TestContext.Current.CancellationToken));
        var configuration = File.ReadAllText(Path.Combine(Foundry, "config.yaml"));
        Assert.Equal(["payments/order-api"], Allowed(configuration));
        Assert.Contains("url: https://microcks.preprod.local\n", configuration, StringComparison.Ordinal);
        Assert.Equal(new Seed("payments-team"), (await new FileSystemTeamFolder(directory).ConfigurationAsync(Payments, TestContext.Current.CancellationToken)).Seed);
        Assert.False(File.Exists(Path.Combine(Foundry, "mappings.yaml")));
    }

    [Fact]
    public async Task A_second_launch_keeps_the_seed_other_keys_and_repositories_without_duplicates()
    {
        Write("config.yaml", "seed: 4211\nprLanguage: fr\nrepositories:\n  github: [payments/order-api, payments/old]\nsetup:\n  delivery: zip\n");

        await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken);

        var configuration = File.ReadAllText(Path.Combine(Foundry, "config.yaml"));
        Assert.Contains("seed: 4211", configuration, StringComparison.Ordinal);
        Assert.Contains("prLanguage: fr", configuration, StringComparison.Ordinal);
        // Once allowed under repositories, once chosen under setup.contracts.
        Assert.Equal(2, configuration.Split("payments/order-api").Length - 1);
        Assert.Contains("payments/old", configuration, StringComparison.Ordinal);
        Assert.Contains("microcks: skipped", configuration, StringComparison.Ordinal);
        Assert.Contains("traffic: skipped", configuration, StringComparison.Ordinal);
        Assert.Contains("ai: none", configuration, StringComparison.Ordinal);
        Assert.Equal(Setup(DeliveryChannel.Zip, null), await Setups().SetupAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(new Seed("4211"), (await new FileSystemTeamFolder(directory).ConfigurationAsync(Payments, TestContext.Current.CancellationToken)).Seed);
    }

    [Fact]
    public async Task A_seed_that_reads_as_a_number_stays_a_text()
    {
        var team = new TeamSpaceId("4211");

        await Setups().RecordAsync(team, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken);

        Assert.Contains("seed: \"4211\"", File.ReadAllText(Path.Combine(directory, "4211", ".foundry", "config.yaml")), StringComparison.Ordinal);
        Assert.Equal(new Seed("4211"), (await new FileSystemTeamFolder(directory).ConfigurationAsync(team, TestContext.Current.CancellationToken)).Seed);
    }

    [Fact]
    public async Task Microcks_skipped_writes_the_traffic_mappings_only_when_there_are_none()
    {
        await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken);
        Assert.Contains("traffic: []", File.ReadAllText(Path.Combine(Foundry, "mappings.yaml")), StringComparison.Ordinal);
        Assert.Empty((await new FileSystemTeamMappings(directory).TrafficAsync(Payments, TestContext.Current.CancellationToken)).Values);

        Write("mappings.yaml", "gherkin: {}\n");
        await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken);
        Assert.Equal("gherkin: {}\n", File.ReadAllText(Path.Combine(Foundry, "mappings.yaml")));
    }

    [Fact]
    public async Task A_new_run_replaces_the_repository_of_the_previous_one_instead_of_adding_it()
    {
        var refunds = new RepositoryName(Forge.GitHub, "payments/refunds");

        await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken);
        await Setups().RecordAsync(Payments, Setup(refunds, DeliveryChannel.Zip, null), TestContext.Current.CancellationToken);

        var configuration = File.ReadAllText(Path.Combine(Foundry, "config.yaml"));
        Assert.Equal(["payments/refunds"], Allowed(configuration));
        Assert.DoesNotContain("payments/order-api", configuration, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("seed: [4211\n")]
    [InlineData("- a list\n")]
    [InlineData("just text\n")]
    public async Task A_present_but_unreadable_configuration_is_configured_in_the_repository_and_never_overwritten(string text)
    {
        Write("config.yaml", text);

        Assert.Equal(SetupState.ConfiguredInRepository, await Setups().StateAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await Setups().SetupAsync(Payments, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<TeamSpaceConfiguredInRepositoryException>(async () => await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken));
        Assert.Equal(text, File.ReadAllText(Path.Combine(Foundry, "config.yaml")));
        Assert.False(File.Exists(Path.Combine(Foundry, "mappings.yaml")));
    }

    [Fact]
    public async Task A_setup_edited_into_something_unreadable_is_still_set_up_but_shows_no_choice()
    {
        Write("config.yaml", "setup:\n  contracts: {forge: svn}\n  delivery: zip\n");

        Assert.Equal(SetupState.SetUp, await Setups().StateAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await Setups().SetupAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_foundry_folder_linked_elsewhere_is_never_read_nor_written()
    {
        var elsewhere = Directory.CreateDirectory(Path.Combine(directory, "claims-team", ".foundry")).FullName;
        File.WriteAllText(Path.Combine(elsewhere, "config.yaml"), "seed: 1\nsetup: {}\n");
        Directory.CreateDirectory(Path.Combine(directory, "payments-team"));
        Directory.CreateSymbolicLink(Foundry, elsewhere);

        Assert.Equal(SetupState.ConfiguredInRepository, await Setups().StateAsync(Payments, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<TeamSpaceConfiguredInRepositoryException>(async () => await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken));
        Assert.Equal("seed: 1\nsetup: {}\n", File.ReadAllText(Path.Combine(elsewhere, "config.yaml")));
        Assert.False(File.Exists(Path.Combine(elsewhere, "mappings.yaml")));
    }

    [Fact]
    public async Task A_team_folder_that_cannot_be_written_is_refused()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Foundry)!);
        File.WriteAllText(Foundry, "a file where the folder should be");

        await Assert.ThrowsAsync<TeamFolderNotWritableException>(async () => await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_team_folder_whose_rights_forbid_to_write_is_refused() =>
        await Assert.ThrowsAsync<TeamFolderNotWritableException>(async () =>
            await new FileSystemTeamSetups("/sys").RecordAsync(new TeamSpaceId("kernel"), Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken));

    [Fact]
    public async Task A_configuration_linked_elsewhere_is_never_read_nor_written()
    {
        var elsewhere = Path.Combine(directory, "other.yaml");
        File.WriteAllText(elsewhere, "seed: 1\nsetup: {}\n");
        Directory.CreateDirectory(Foundry);
        File.CreateSymbolicLink(Path.Combine(Foundry, "config.yaml"), elsewhere);

        Assert.Equal(SetupState.ConfiguredInRepository, await Setups().StateAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await Setups().SetupAsync(Payments, TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<TeamSpaceConfiguredInRepositoryException>(async () => await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken));
        Assert.Equal("seed: 1\nsetup: {}\n", File.ReadAllText(elsewhere));
    }

    [Fact]
    public async Task A_configuration_linked_to_a_file_of_its_own_space_is_never_read()
    {
        await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken);
        File.Move(Path.Combine(Foundry, "config.yaml"), Path.Combine(Foundry, "kept.yaml"));
        File.CreateSymbolicLink(Path.Combine(Foundry, "config.yaml"), Path.Combine(Foundry, "kept.yaml"));

        Assert.Null(await Setups().SetupAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_foundry_folder_linked_inside_its_own_space_is_never_written()
    {
        var inside = Directory.CreateDirectory(Path.Combine(directory, "payments-team", "settings")).FullName;
        Directory.CreateSymbolicLink(Foundry, inside);

        await Assert.ThrowsAsync<TeamSpaceConfiguredInRepositoryException>(async () => await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken));
        Assert.Empty(Directory.EnumerateFileSystemEntries(inside));
    }

    [Theory]
    [InlineData(", serviceAccount: foundry-reader", true)]
    [InlineData("", false)]
    public async Task A_microcks_choice_without_its_service_account_shows_no_choice(string account, bool shown)
    {
        Write("config.yaml", "setup:\n  contracts: {forge: github, repository: payments/order-api, files: '**/openapi.yaml'}\n  delivery: zip\n"
            + "  microcks: {url: 'https://microcks.preprod.local'" + account + "}\n");

        Assert.Equal(SetupState.SetUp, await Setups().StateAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(shown, await Setups().SetupAsync(Payments, TestContext.Current.CancellationToken) is not null);
    }

    [Fact]
    public async Task A_first_launch_adds_its_repository_once_beside_another_allowed_one()
    {
        Write("config.yaml", "seed: 4211\nrepositories:\n  github: [payments/old]\nsetup:\n  delivery: zip\n");

        await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken);

        Assert.Equal(["payments/old", "payments/order-api"], Allowed(File.ReadAllText(Path.Combine(Foundry, "config.yaml"))));
    }

    [Fact]
    public async Task A_mappings_file_linked_elsewhere_is_left_alone()
    {
        var elsewhere = Path.Combine(directory, "other.yaml");
        File.WriteAllText(elsewhere, "kept\n");
        Directory.CreateDirectory(Foundry);
        File.CreateSymbolicLink(Path.Combine(Foundry, "mappings.yaml"), elsewhere);

        await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken);

        Assert.Equal("kept\n", File.ReadAllText(elsewhere));
    }

    [Fact]
    public async Task Concurrent_runs_of_one_team_space_leave_one_whole_configuration_and_no_temporary_file()
    {
        var setups = Setups();

        await Task.WhenAll(Enumerable.Range(0, 32).Select(_ => Task.Run(async () => await setups.RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken), TestContext.Current.CancellationToken)));

        Assert.Equal(Setup(DeliveryChannel.Zip, null), await setups.SetupAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(["config.yaml", "mappings.yaml"], Directory.EnumerateFileSystemEntries(Foundry).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task The_async_members_record_the_first_launch_and_read_it_back()
    {
        var setups = Setups();
        var chosen = Setup(DeliveryChannel.Zip, null);

        Assert.Equal(SetupState.FirstLaunch, await setups.StateAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await setups.SetupAsync(Payments, TestContext.Current.CancellationToken));

        await setups.RecordAsync(Payments, chosen, TestContext.Current.CancellationToken);

        Assert.Equal(SetupState.SetUp, await setups.StateAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(chosen, await setups.SetupAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(["payments/order-api"], Allowed(File.ReadAllText(Path.Combine(Foundry, "config.yaml"))));
        Assert.True(File.Exists(Path.Combine(Foundry, "mappings.yaml")));
    }

    [Fact]
    public async Task A_configuration_written_by_hand_is_configured_in_the_repository_for_the_async_members()
    {
        Write("config.yaml", "seed: 4211\n");

        Assert.Equal(SetupState.ConfiguredInRepository, await Setups().StateAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await Setups().SetupAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Concurrent_async_runs_of_one_team_space_leave_one_whole_configuration()
    {
        var setups = Setups();

        await Task.WhenAll(Enumerable.Range(0, 32).Select(_ => setups.RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken).AsTask()));

        Assert.Equal(Setup(DeliveryChannel.Zip, null), await setups.SetupAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Equal(["config.yaml", "mappings.yaml"], Directory.EnumerateFileSystemEntries(Foundry).Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task The_setups_of_two_team_spaces_stay_apart()
    {
        var claims = new TeamSpaceId("claims-team");

        await Setups().RecordAsync(Payments, Setup(DeliveryChannel.Zip, null), TestContext.Current.CancellationToken);

        Assert.Equal(SetupState.FirstLaunch, await Setups().StateAsync(claims, TestContext.Current.CancellationToken));
        Assert.Null(await Setups().SetupAsync(claims, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("State", "teamSpaceId")]
    [InlineData("Setup", "teamSpaceId")]
    [InlineData("Record", "teamSpaceId")]
    [InlineData("Record", "setup")]
    public async Task Every_argument_is_required(string member, string parameter)
    {
        Func<Task> call = (member, parameter) switch
        {
            ("State", _) => async () => await Setups().StateAsync(null!, TestContext.Current.CancellationToken),
            ("Setup", _) => async () => await Setups().SetupAsync(null!, TestContext.Current.CancellationToken),
            ("Record", "teamSpaceId") => async () => await Setups().RecordAsync(null!, Setup(DeliveryChannel.PullRequests, null), TestContext.Current.CancellationToken),
            _ => async () => await Setups().RecordAsync(Payments, null!, TestContext.Current.CancellationToken),
        };

        await Assert.ThrowsAsync<ArgumentNullException>(parameter, call);
    }

    public void Dispose() => Directory.Delete(directory, recursive: true);

    private static TeamSetup Setup(DeliveryChannel channel, MicrocksLink? microcks) => Setup(OrderApi, channel, microcks);

    private static TeamSetup Setup(RepositoryName repository, DeliveryChannel channel, MicrocksLink? microcks) =>
        new(new ContractSource(repository, new ContractFilePattern("**/openapi.{yaml,json}")), new DeliveryPlan(channel, microcks));

    private FileSystemTeamSetups Setups() => new(directory);

    private void Write(string file, string text)
    {
        Directory.CreateDirectory(Foundry);
        File.WriteAllText(Path.Combine(Foundry, file), text);
    }

    /// <summary>The GitHub repositories the configuration allows, read as YAML.</summary>
    private static List<string> Allowed(string configuration)
    {
        var yaml = new YamlStream();
        yaml.Load(new StringReader(configuration));
        var repositories = (YamlMappingNode)((YamlMappingNode)yaml.Documents[0].RootNode).Children[new YamlScalarNode("repositories")];
        return [.. ((YamlSequenceNode)repositories.Children[new YamlScalarNode("github")]).Children.Select(name => ((YamlScalarNode)name).Value!)];
    }
}
