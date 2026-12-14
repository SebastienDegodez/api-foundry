using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.UnitTest.TeamContext;

/// <summary>
/// The asynchronous members of the team folder read <c>config.yaml</c> as the synchronous ones do (E1.1, E2.4, E4.5, §11
/// Isolation): the same primary source, repositories and AI choice, the same refusals, one file read without blocking.
/// Real temporary directories, no double.
/// </summary>
public sealed class FileSystemTeamFolderAsyncTest : IDisposable
{


    [Fact]
    public async Task The_divergence_handling_read_asynchronously_is_the_one_read_synchronously()
    {
        Write("divergences:\n  mode: not-a-mode\n");
        var folder = new FileSystemTeamFolder(directory);

        Assert.Equal(folder.HandlingOf(Payments), await folder.HandlingOfAsync(Payments, TestContext.Current.CancellationToken));
    }

    private static readonly TeamSpaceId Payments = new("payments-team");

    private readonly string directory = Directory.CreateTempSubdirectory("team-spaces").FullName;

    public void Dispose() => Directory.Delete(directory, recursive: true);

    [Fact]
    public async Task The_configuration_read_asynchronously_gives_the_primary_source_repositories_and_AI_choice_of_the_file()
    {
        Write("sources:\n  primary: microcks\nrepositories:\n  github: [payments/order-api]\nai: openai\n");
        var folder = new FileSystemTeamFolder(directory);

        Assert.Equal(PrimarySource.Microcks.Identifier, (await folder.PrimarySourceAsync(Payments, TestContext.Current.CancellationToken)).Identifier);
        var repositories = await folder.RepositoriesAsync(Payments, TestContext.Current.CancellationToken);
        Assert.True(repositories.Allows(new RepositoryName(Forge.GitHub, "payments/order-api")));
        Assert.Equal(AiProvider.Named("openai"), await folder.AiProviderOfAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ai: none\n")]
    [InlineData("sources:\n  primary: [not, a, name]\nrepositories: {azure-devops: [contoso/Payments/order-api]}\n")]
    public async Task The_asynchronous_members_answer_as_the_synchronous_ones_for_each_configuration(string configuration)
    {
        Write(configuration);
        var folder = new FileSystemTeamFolder(directory);
        var cancellationToken = TestContext.Current.CancellationToken;

        Assert.Equal(folder.PrimarySource(Payments).Identifier, (await folder.PrimarySourceAsync(Payments, cancellationToken)).Identifier);
        Assert.Equal(folder.Repositories(Payments).Names(), (await folder.RepositoriesAsync(Payments, cancellationToken)).Names());
        Assert.Equal(folder.AiProviderOf(Payments), await folder.AiProviderOfAsync(Payments, cancellationToken));
    }

    [Fact]
    public async Task A_team_space_without_configuration_reads_the_defaults_asynchronously()
    {
        var folder = new FileSystemTeamFolder(directory);
        var cancellationToken = TestContext.Current.CancellationToken;

        Assert.Equal(PrimarySource.Git.Identifier, (await folder.PrimarySourceAsync(Payments, cancellationToken)).Identifier);
        Assert.Empty((await folder.RepositoriesAsync(Payments, cancellationToken)).Names());
        Assert.Null(await folder.AiProviderOfAsync(Payments, cancellationToken));
    }

    [Fact]
    public async Task A_configuration_that_is_not_yaml_is_refused_asynchronously_as_the_synchronous_one_is()
    {
        Write("sources: [\n");
        var folder = new FileSystemTeamFolder(directory);

        Assert.Throws<IOException>(() => folder.PrimarySource(Payments));
        await Assert.ThrowsAsync<IOException>(() => folder.PrimarySourceAsync(Payments, TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task A_null_team_space_is_refused_by_the_asynchronous_members()
    {
        var folder = new FileSystemTeamFolder(directory);

        var primary = await Assert.ThrowsAsync<ArgumentNullException>(() => folder.PrimarySourceAsync(null!, TestContext.Current.CancellationToken).AsTask());
        var repositories = await Assert.ThrowsAsync<ArgumentNullException>(() => folder.RepositoriesAsync(null!, TestContext.Current.CancellationToken).AsTask());
        var ai = await Assert.ThrowsAsync<ArgumentNullException>(() => folder.AiProviderOfAsync(null!, TestContext.Current.CancellationToken).AsTask());

        Assert.Equal(["teamSpaceId", "teamSpaceId", "teamSpaceId"], new[] { primary.ParamName, repositories.ParamName, ai.ParamName });
    }

    [Fact]
    public async Task The_asynchronous_texts_and_dictionaries_are_the_synchronous_ones()
    {
        var foundry = Directory.CreateDirectory(Path.Combine(directory, Payments.Value, ".foundry")).FullName;
        Directory.CreateDirectory(Path.Combine(foundry, "dictionaries"));
        File.WriteAllText(Path.Combine(foundry, "dictionaries", "customer.csv"), "Ana\nBob\n");
        Directory.CreateDirectory(Path.Combine(foundry, "memory"));
        File.WriteAllText(Path.Combine(foundry, "memory", "memory.yaml"), "field: customer.id\n");
        var folder = new FileSystemTeamFolder(directory);
        var cancellationToken = TestContext.Current.CancellationToken;
        var customer = new DictionaryName("customer.csv");
        var absent = new DictionaryName("absent.csv");
        var memory = new DictionaryName("memory.yaml");

        Assert.Equal(folder.DictionaryText(Payments, customer), await folder.DictionaryTextAsync(Payments, customer, cancellationToken));
        Assert.Null(await folder.DictionaryTextAsync(Payments, absent, cancellationToken));
        Assert.Equal(folder.MemoryText(Payments, memory), await folder.MemoryTextAsync(Payments, memory, cancellationToken));
        Assert.Null(await folder.MemoryTextAsync(Payments, absent, cancellationToken));
        Assert.Equal(folder.ConfigurationTextOf(Payments), await folder.ConfigurationTextOfAsync(Payments, cancellationToken));
        Assert.Equal(folder.ConfigurationUnreadable(Payments), await folder.ConfigurationUnreadableAsync(Payments, cancellationToken));
        Assert.Equal(folder.ReadDictionary(customer, "Ana\nBob\n").Values, (await folder.ReadDictionaryAsync(customer, "Ana\nBob\n", cancellationToken)).Values);
        Assert.Equal(folder.ReadConfiguration("prLanguage: fr\n"), await folder.ReadConfigurationAsync("prLanguage: fr\n", cancellationToken));
    }

    [Fact]
    public async Task A_configuration_that_is_not_utf8_text_is_unreadable_for_the_asynchronous_member_too()
    {
        var foundry = Directory.CreateDirectory(Path.Combine(directory, Payments.Value, ".foundry")).FullName;
        File.WriteAllBytes(Path.Combine(foundry, "config.yaml"), [0xFF, 0xFE, 0x00]);
        var folder = new FileSystemTeamFolder(directory);

        Assert.True(folder.ConfigurationUnreadable(Payments));
        Assert.True(await folder.ConfigurationUnreadableAsync(Payments, TestContext.Current.CancellationToken));
        Assert.Null(await folder.ConfigurationTextOfAsync(Payments, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_dictionary_or_memory_file_that_is_not_utf8_text_is_refused_asynchronously()
    {
        var foundry = Directory.CreateDirectory(Path.Combine(directory, Payments.Value, ".foundry")).FullName;
        Directory.CreateDirectory(Path.Combine(foundry, "dictionaries"));
        File.WriteAllBytes(Path.Combine(foundry, "dictionaries", "broken.csv"), [0xFF, 0xFE, 0x00]);
        var folder = new FileSystemTeamFolder(directory);
        var broken = new DictionaryName("broken.csv");

        Assert.Throws<DictionaryNotReadableException>(() => folder.DictionaryText(Payments, broken));
        await Assert.ThrowsAsync<DictionaryNotReadableException>(() => folder.DictionaryTextAsync(Payments, broken, TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task The_asynchronous_configuration_dictionaries_memory_and_disabled_algorithms_are_the_synchronous_ones()
    {
        var foundry = Directory.CreateDirectory(Path.Combine(directory, Payments.Value, ".foundry")).FullName;
        File.WriteAllText(Path.Combine(foundry, "config.yaml"), "seed: 4211\nprLanguage: fr\ndisabledAlgorithms: [audit.naming]\n");
        Directory.CreateDirectory(Path.Combine(foundry, "dictionaries"));
        File.WriteAllText(Path.Combine(foundry, "dictionaries", "customer.csv"), "Ana\nBob\n");
        Directory.CreateDirectory(Path.Combine(foundry, "memory"));
        File.WriteAllText(Path.Combine(foundry, "memory", "memory.yaml"), "customer.id: [CUS-1]\n");
        var folder = new FileSystemTeamFolder(directory);
        var cancellationToken = TestContext.Current.CancellationToken;

        var configuration = await folder.ConfigurationAsync(Payments, cancellationToken);
        Assert.Equal(new Seed("4211"), configuration.Seed);
        Assert.Equal(folder.Dictionaries(Payments), await folder.DictionariesAsync(Payments, cancellationToken));
        Assert.Equal(
            [$"{"customer.csv"}=Bob"],
            (await folder.ReadDictionariesAsync(Payments, cancellationToken)).Select(dictionary => $"{dictionary.Name.Value}={string.Join(',', dictionary.Values)}"));
        Assert.Equal(
            [$"{"memory.yaml"}=CUS-1"],
            (await folder.ReadMemoryAsync(Payments, cancellationToken)).Select(dictionary => $"{dictionary.Name.Value}={string.Join(',', dictionary.Values)}"));
        var disabled = await folder.DisabledAlgorithmsAsync(Payments, cancellationToken);
        Assert.Equal(folder.DisabledAlgorithms(Payments).Names.Count, disabled.Names.Count);
        Assert.Single(disabled.Names);
    }

    private void Write(string configuration)
    {
        var foundry = Directory.CreateDirectory(Path.Combine(directory, Payments.Value, ".foundry")).FullName;
        File.WriteAllText(Path.Combine(foundry, "config.yaml"), configuration);
    }
}
