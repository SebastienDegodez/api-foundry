using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.Stores;
using Foundry.UnitTest.ProposalAdapters;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The rules of the SDK repositories (EP-007) the scenarios of sdk-repository.feature do not reach: what a root may hold,
/// every right missing named, an API that keeps its repository, and the store of the files of the instance.
/// </summary>
public sealed class SdkRepositoryRulesTests : IDisposable
{
    private static readonly SdkTarget Payments = new(new ApiName("acme-payments"), ClientLanguage.CSharp);
    private static readonly RepositoryName Dotnet = new(Forge.GitHub, "payments-team/acme-payments-sdk-dotnet");
    private static readonly RepositoryName Other = new(Forge.GitHub, "payments-team/acme-payments-sdk-other");

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sdk-rules-").FullName;

    public static TheoryData<string> Modes => ["file", "sqlite"];

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Directory.Delete(folder, recursive: true);
    }

    [Theory]
    [InlineData("README")]
    [InlineData("readme.md")]
    [InlineData("README.rst")]
    [InlineData("LICENSE")]
    [InlineData("License.txt")]
    [InlineData(".gitignore")]
    public void A_starter_file_of_a_forge_is_accepted(string name) =>
        new RepositoryRoot([new RootEntry(name, false)]).RequireOnlyStarterFiles();

    [Theory]
    [InlineData("README", true)]
    [InlineData(".gitignore", true)]
    [InlineData(".GITIGNORE", false)]
    [InlineData("READMEFIRST.md", false)]
    [InlineData(".gitattributes", false)]
    [InlineData("LICENSES", false)]
    public void Anything_else_at_the_root_is_named(string name, bool folder)
    {
        var refused = Assert.Throws<SdkRepositoryNotEmptyException>(() => new RepositoryRoot([new RootEntry("LICENSE", false), new RootEntry(name, folder)]).RequireOnlyStarterFiles());
        Assert.Equal([name], refused.Extra);
    }

    [Fact]
    public void An_empty_repository_is_accepted() => RepositoryRoot.Empty.RequireOnlyStarterFiles();

    [Fact]
    public void Every_right_missing_is_named_in_the_order_of_the_initialisation() =>
        Assert.Equal(["contents: write", "pull_requests: write", "workflows: write"],
            Assert.Throws<SdkRepositoryRightMissingException>(() => new ForgeRights(["metadata", "Workflows"]).RequireSdkRights()).Missing);

    [Fact]
    public void Repositories_read_in_part_stay_so_without_those_of_some_APIs()
    {
        var read = new SdkRepositories([new SdkRepository(Payments, Dotnet)]);
        var others = new HashSet<ApiName> { new("acme-orders") };

        Assert.Equal((true, false), (read.Except(others).ReadWhole, read.ReadInPart().Except(others).ReadWhole));
    }

    [Fact]
    public void An_API_keeps_the_repository_it_was_given_first_in_a_language()
    {
        var kept = new SdkRepositories([new SdkRepository(Payments, Dotnet)]);

        var refused = Assert.Throws<SdkTargetAlreadyServedException>(() => kept.Admits(new SdkRepository(Payments, Other)));

        Assert.Equal((Payments, Dotnet), (refused.Target, refused.Repository));
    }

    [Fact]
    public void A_repository_given_again_as_it_is_is_not_new_and_another_is()
    {
        var kept = new SdkRepositories([new SdkRepository(Payments, Dotnet)]);

        Assert.False(kept.Admits(new SdkRepository(Payments, Dotnet)));
        Assert.True(kept.Admits(new SdkRepository(new SdkTarget(new ApiName("acme-orders"), ClientLanguage.CSharp), Other)));
    }

    // Azure DevOps names an organization, a project and a repository regardless of case.
    [Theory]
    [MemberData(nameof(Modes))]
    public async Task A_repository_of_Azure_Repos_written_in_another_case_is_the_same_one(string mode)
    {
        var store = StoreOf(mode);
        var token = TestContext.Current.CancellationToken;
        var given = new SdkRepository(Payments, new RepositoryName(Forge.AzureDevOps, "contoso/Payments/acme-sdk"));
        var written = new RepositoryName(Forge.AzureDevOps, "Contoso/payments/ACME-sdk");
        await store.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), given, token);
        await store.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Payments, written), token);

        var orders = new SdkTarget(new ApiName("acme-orders"), ClientLanguage.CSharp);
        var refused = await Assert.ThrowsAsync<SdkRepositoryAlreadyGivenException>(() => store.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(orders, written), token));

        Assert.Equal(Payments, refused.Holder);
        Assert.Equal([given], (await store.ReadAsync(token)).All);
    }

    [Fact]
    public void Two_forges_never_hold_the_same_repository() =>
        Assert.False(new RepositoryName(Forge.AzureDevOps, "contoso/payments/acme-sdk").IsThatOf(new RepositoryName(Forge.GitHub, "contoso/payments")));

    [Fact]
    public void The_repositories_of_an_API_are_only_its_own()
    {
        var orders = new SdkRepository(new SdkTarget(new ApiName("acme-orders"), ClientLanguage.CSharp), Other);

        Assert.Equal([orders], new SdkRepositories([new SdkRepository(Payments, Dotnet), orders]).Of(new ApiName("acme-orders")));
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task The_store_records_a_repository_once_and_refuses_one_given_meanwhile(string mode)
    {
        var store = StoreOf(mode);
        var token = TestContext.Current.CancellationToken;
        await store.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Payments, Dotnet), token);
        await store.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Payments, Dotnet), token);

        var orders = new SdkTarget(new ApiName("acme-orders"), ClientLanguage.CSharp);
        var refused = await Assert.ThrowsAsync<SdkRepositoryAlreadyGivenException>(() => store.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(orders, Dotnet), token));

        Assert.Equal(Payments, refused.Holder);
        Assert.Equal([new SdkRepository(Payments, Dotnet)], (await store.ReadAsync(token)).All);
    }

    [Fact]
    public async Task The_file_store_skips_and_reports_a_line_it_cannot_read()
    {
        var file = Path.Combine(folder, ".client-generation", "sdk-repositories.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        var valid = SdkRepositoryLines.LineOf(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Payments, Dotnet));
        await File.WriteAllTextAsync(file, "{torn\n" + """{"id":"x","api":"a","language":"python","forge":"github","repository":"o/r"}""" + "\n"
            + """{"id":"x","api":"a","language":"csharp","forge":"gitlab","repository":"o/r"}""" + "\n{}\n" + valid + "\n", Encoding.UTF8, TestContext.Current.CancellationToken);
        var skipped = new List<string>();

        var read = await new FileSdkRepositories(folder, skipped.Add).ReadAsync(TestContext.Current.CancellationToken);

        Assert.Equal([new SdkRepository(Payments, Dotnet)], read.All);
        Assert.Equal(Enumerable.Repeat("an SDK repository that cannot be read", 4), skipped);
    }

    [Theory]
    [MemberData(nameof(Modes))]
    public async Task Nothing_is_given_before_the_first_repository(string mode) =>
        Assert.Empty((await StoreOf(mode).ReadAsync(TestContext.Current.CancellationToken)).All);

    [Fact]
    public async Task The_database_refuses_an_API_a_second_repository_in_a_language_given_meanwhile()
    {
        var store = StoreOf("sqlite");
        var token = TestContext.Current.CancellationToken;
        await store.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Payments, Dotnet), token);

        var refused = await Assert.ThrowsAsync<SdkTargetAlreadyServedException>(() => store.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Payments, Other), token));

        Assert.Equal(Dotnet, refused.Repository);
    }

    private ISdkRepositoryWriterGateway StoreOf(string mode) => mode == "file"
        ? new FileSdkRepositories(folder)
        : new DatabaseSdkRepositories(new SqliteStateDatabase(SqliteSchema.AppliedIn(folder)));

    [Fact]
    public void A_repository_given_to_an_API_shows_its_forge_and_is_to_initialise() =>
        Assert.Equal([new SdkRepositoryViewModel("acme-payments", "csharp", "github", "payments-team/acme-payments-sdk-dotnet", "toInitialize")],
            SdkRepositoryViews.Of([new SdkRepository(Payments, Dotnet)]));
}
