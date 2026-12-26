using System.Text;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Access;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.Forges;
using Foundry.Infrastructure.GitHub;
using Foundry.Infrastructure.Stores;
using Foundry.SharedKernel.Events;
using Foundry.UnitTest.Authorization;
using Foundry.UnitTest.ProposalAdapters;
using Foundry.UnitTest.Recette;
using Microsoft.Extensions.Configuration;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// The rules of the regeneration of an SDK (EP-007) the scenarios of sdk-regeneration.feature do not reach: what names a commit,
/// the journal of the contracts imported, in files as in the database, the commit a version is found at, the issuer of the
/// workflows of a GitHub, and the refusals of an SDK repository that is not one.
/// </summary>
public sealed class SdkRegenerationRulesTests : IDisposable
{
    private const string Hash = "3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6";
    private const string Later = "4a0d3b21c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6f7";

    private static readonly SdkTarget Payments = new(new ApiName("acme-payments"), ClientLanguage.CSharp);
    private static readonly SdkTarget Ledger = new(new ApiName("acme-ledger"), ClientLanguage.CSharp);
    private static readonly RepositoryName Contracts = new(Forge.GitHub, "payments-team/acme-payments-api");
    private static readonly ContractSource Source = new(Contracts, new RepositoryPath("openapi/acme-payments.yaml"));

    private readonly string folder = Directory.CreateTempSubdirectory("foundry-sdk-rules-").FullName;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Theory]
    [InlineData(Hash)]
    [InlineData("3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e63f9c2a10b1c2d3e4f5a6b7c8")]
    public void A_commit_is_its_whole_identifier(string text) => Assert.Equal(text, new ContractCommit(text).Value);

    [Theory]
    [InlineData("main")]
    [InlineData("3f9c2a1")]
    [InlineData("3F9C2A10B1C2D3E4F5A6B7C8D9E0F1A2B3C4D5E6")]
    [InlineData("../../../../../../../../../../../../main/")]
    [InlineData("")]
    [InlineData(null)]
    public void Any_other_text_names_no_commit(string? text) => Assert.Equal(text ?? string.Empty, Assert.Throws<ContractCommitInvalidException>(() => new ContractCommit(text!)).Text);

    [Theory]
    [InlineData("812734", "refs/heads/main", "schedule", true)]
    [InlineData("812734", "refs/heads/main", "workflow_dispatch", true)]
    [InlineData("812734", "refs/heads/main", "repository_dispatch", true)]
    [InlineData("812734", "refs/heads/main", "push", false)]
    [InlineData("812734", "refs/heads/main", "issue_comment", false)]
    [InlineData("812734", "refs/heads/main", "workflow_run", false)]
    [InlineData("812735", "refs/heads/main", "schedule", false)]
    [InlineData("", "refs/heads/main", "schedule", false)]
    [InlineData("812734", "main", "schedule", false)]
    [InlineData("812734", "refs/heads/main2", "schedule", false)]
    [InlineData("812734", "refs/heads/main", "", false)]
    [InlineData("812734", "refs/heads/main", "pull_request_review", false)]
    public void A_repository_admits_its_own_runs_on_its_default_branch(string repository, string reference, string started, bool admitted) =>
        Assert.Equal(admitted, new SdkRepositoryIdentity("812734", "main").Admits(new PipelineRun(repository, new PipelineTrigger(reference, started))));

    // The token of Azure DevOps names no event but its pipeline, which nobody but Foundry chose.
    [Theory]
    [InlineData("812734", "refs/heads/main", true)]
    [InlineData("812735", "refs/heads/main", false)]
    [InlineData("812734", "refs/heads/other", false)]
    [InlineData("812734", "refs/pull/1/merge", false)]
    [InlineData("812734", "refs/tags/main", false)]
    [InlineData("812734", "main", false)]
    public void A_run_that_names_its_pipeline_is_admitted_on_the_default_branch_alone(string repository, string reference, bool admitted) =>
        Assert.Equal(admitted, new SdkRepositoryIdentity("812734", new RegenerationBranch("main", "7")).Admits(new PipelineRun(repository, PipelineTrigger.OfPipeline(reference, "7"))));

    // Neither side is ever believed without the other: what Foundry could not read of its forge, or what a token does not name.
    [Theory]
    [InlineData(null, "7", "7", true)]
    [InlineData(null, "9", "7", false)]
    [InlineData(null, "7", null, false)]
    [InlineData(null, null, "7", false)]
    [InlineData(null, null, null, false)]
    [InlineData("schedule", null, "7", false)]
    [InlineData("schedule", "7", "7", false)]
    [InlineData("schedule", "7", null, false)]
    public void A_run_is_admitted_by_the_pipeline_its_forge_names(string? started, string? pipeline, string? regeneration, bool admitted) =>
        Assert.Equal(admitted, new SdkRepositoryIdentity("812734", new RegenerationBranch("main", regeneration))
            .Admits(new PipelineRun("812734", new PipelineTrigger("refs/heads/main", new RunStart(started, pipeline)))));

    [Theory]
    [InlineData("payments/acme-payments-sdk-dotnet", false)]
    [InlineData("contoso/payments/acme-payments-sdk-dotnet", true)]
    public void A_repository_as_a_person_writes_it_tells_its_forge(string text, bool azure)
    {
        var repository = RepositoryName.Written(text);

        Assert.Equal((azure ? Forge.AzureDevOps : Forge.GitHub, text), (repository.Forge, repository.Value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("acme-payments-sdk-dotnet")]
    [InlineData("contoso//acme-payments-sdk-dotnet")]
    [InlineData("a/b/c/d")]
    public void A_text_that_names_no_repository_of_either_forge_is_refused(string? text) =>
        Assert.Throws<RepositoryLocationInvalidException>(() => RepositoryName.Written(text));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_journal_keeps_the_contracts_in_order_and_never_one_twice(bool database)
    {
        var journal = Journal(database);
        Assert.Null((await journal.ReadAsync(Token)).LastOf(Payments));
        Assert.True((await journal.ReadAsync(Token)).ShouldImport(Payments, new ApiVersion("2.3.0")));

        var (first, second) = (Imported(Payments, "2.3.0", Hash), Imported(Payments, "2.4.0", Later));
        var pass = PassId.New();
        await journal.RecordAsync(new SdkContractImportId(pass, Payments), first, Token);
        await journal.RecordAsync(new SdkContractImportId(pass, Payments), second, Token);
        Assert.Equal(first.Revision, (await Journal(database).ReadAsync(Token)).LastOf(Payments));

        await journal.RecordAsync(new SdkContractImportId(PassId.New(), Payments), second, Token);
        await journal.RecordAsync(new SdkContractImportId(pass, Ledger), Imported(Ledger, "1.0.0", Hash), Token);
        var imports = await Journal(database).ReadAsync(Token);
        Assert.Equal(second.Revision, imports.LastOf(Payments));
        Assert.Equal(first.Revision, imports.At(Payments, new ContractReference(Contracts, new ContractCommit(Hash))));
        Assert.Null(imports.At(Payments, new ContractReference(new RepositoryName(Forge.GitHub, "payments-team/other"), new ContractCommit(Hash))));
        Assert.Null(imports.At(Ledger, new ContractReference(Contracts, new ContractCommit(Later))));
        Assert.False(imports.ShouldImport(Payments, new ApiVersion("2.4.0")));
        // A version rolled back is in force again: it is told again.
        Assert.True(imports.ShouldImport(Payments, new ApiVersion("2.3.0")));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("""{"id":"1","api":"a","language":"python","version":"1","forge":"github","repository":"o/r","path":"p","commit":"3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6","sdkRepository":"812734","at":"x"}""")]
    [InlineData("""{"id":"1","api":"a","language":"cobol","version":"1","forge":"github","repository":"o/r","path":"p","commit":"3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6","sdkRepository":"812734","at":"x"}""")]
    [InlineData("""{"id":"1","api":"a","language":"csharp","version":"1","forge":"github","repository":"o","path":"p","commit":"3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6","sdkRepository":"812734","at":"x"}""")]
    [InlineData("""{"id":"1","api":"a","language":"csharp","version":"1","forge":"github","repository":"o/r","path":"p","commit":"main","sdkRepository":"812734","at":"x"}""")]
    [InlineData("""{"id":"1","api":"a","language":"csharp","version":"1","forge":"github","repository":"o/r","path":"p","commit":"3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6","at":"x"}""")]
    [InlineData("""{"id":"1","api":"a","language":"csharp","version":"1","forge":"gitlab","repository":"o/r","path":"p","commit":"3f9c2a10b1c2d3e4f5a6b7c8d9e0f1a2b3c4d5e6","sdkRepository":"812734","at":"x"}""")]
    public void A_line_that_cannot_be_read_is_skipped_and_told(string line)
    {
        var skipped = new List<string>();
        var good = SdkContractLines.LineOf(new SdkContractImportId(PassId.New(), Payments), Imported(Payments, "2.4.0", Hash), DateTimeOffset.UnixEpoch);

        var imports = SdkContractLines.ImportsOf([line, good], skipped.Add);

        Assert.Equal("2.4.0", imports.LastOf(Payments)?.Version.Value);
        Assert.Equal(["a contract imported for an SDK repository that cannot be read"], skipped);
    }

    // The repository may already hold a later version than the one Microcks imported.
    [Fact]
    public async Task The_commit_of_a_version_is_the_last_one_whose_contract_declares_it()
    {
        var forge = new Commits((Later, "2.5.0"), (Hash, "2.4.0"), ("1a2b3c4d5e6f708192a3b4c5d6e7f8091a2b3c4d", "2.4.0"));

        Assert.Equal(Hash, (await Origins(forge).OriginOfAsync(ApiIdentity.Of("acme-payments", "2.4.0"), Token))?.Commit.Value);
        Assert.Null(await Origins(forge).OriginOfAsync(ApiIdentity.Of("acme-payments", "2.6.0"), Token));
    }

    [Fact]
    public async Task A_contract_of_no_file_of_a_bound_repository_or_of_another_forge_has_no_commit()
    {
        var api = ApiIdentity.Of("acme-payments", "2.4.0");
        var forge = new Commits((Hash, "2.4.0"));
        var azure = new RepositoryName(Forge.AzureDevOps, "contoso/Payments/api");

        Assert.Null(await Origins(forge, []).OriginOfAsync(api, Token));
        Assert.Null(await Origins(forge, [new PublishedContractFile(azure, "a.yaml", null)]).OriginOfAsync(api, Token));
        Assert.Null(await Origins(forge).FileAtAsync(new ContractOrigin(new ContractSource(azure, Source.Path), new ContractCommit(Hash)), Token));
        Assert.Null(await Origins(forge).OriginOfAsync(ApiIdentity.Of("acme-ledger", "2.4.0"), Token));
    }

    [Fact]
    public async Task While_Microcks_does_not_answer_the_contract_is_unreadable()
    {
        var origins = new ForgeSdkContractOrigins(new Dictionary<Forge, ISdkContractForge>(), new MicrocksImports(null), Declared());

        Assert.Equal(Payments.Api, (await Assert.ThrowsAsync<SdkContractUnreadableException>(() => origins.OriginOfAsync(ApiIdentity.Of("acme-payments", "2.4.0"), Token))).Api);
    }

    // One SDK whose forge fails keeps no other from being followed.
    [Fact]
    public async Task An_API_whose_repository_does_not_answer_does_not_stop_the_others()
    {
        var repositories = new FileSdkRepositories(folder);
        await repositories.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Ledger, new RepositoryName(Forge.GitHub, "payments-team/ledger-sdk")), Token);
        await repositories.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Payments, new RepositoryName(Forge.GitHub, "payments-team/payments-sdk")), Token);
        var events = new Told();
        var follow = new FollowSdkContractsUseCase(repositories, Pass(new FailingFor(Ledger.Api), new SdkContractSearches(TimeProvider.System)), Journal(false), events);

        var failed = await Assert.ThrowsAsync<AggregateException>(() => follow.HandleAsync(new FollowSdkContractsCommand(PassId.New()), Token));

        Assert.IsType<SdkRepositoryForgeUnavailableException>(Assert.Single(failed.InnerExceptions));
        Assert.Equal([Payments], events.Imported.Select(imported => imported.Target));
        Assert.Null((await Journal(false).ReadAsync(Token)).LastOf(Ledger));
    }

    [Fact]
    public async Task A_repository_the_application_no_longer_reads_is_told_and_nothing_is_kept_of_its_version()
    {
        var repositories = new FileSdkRepositories(folder);
        await repositories.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Payments, new RepositoryName(Forge.GitHub, "payments-team/payments-sdk")), Token);
        var sources = new SdkContractSourcesOfAPass(new InForce(), new Searched(), new RepositoriesKnownBy("gone"), new SdkContractSearches(TimeProvider.System));

        var failed = await Assert.ThrowsAsync<AggregateException>(() => new FollowSdkContractsUseCase(repositories, sources, Journal(false), new Told()).HandleAsync(new FollowSdkContractsCommand(PassId.New()), Token));

        Assert.Equal("payments-team/payments-sdk", Assert.IsType<SdkRepositoryNotReachableException>(Assert.Single(failed.InnerExceptions)).Repository.Value);
        Assert.Null((await Journal(false).ReadAsync(Token)).LastOf(Payments));
    }

    [Fact]
    public void The_repository_recognised_is_the_one_of_the_first_import_of_this_SDK_alone()
    {
        var imports = new SdkContractImports([Imported(Ledger, "1.0.0", Hash), Imported(Payments, "2.3.0", Hash) with { Sdk = new KnownSdk(Payments, "7") }, Imported(Payments, "2.4.0", Later)]);

        Assert.True(imports.Recognises(Payments, new SdkRepositoryIdentity("7", "main")));
        Assert.False(imports.Recognises(Payments, new SdkRepositoryIdentity("812734", "main")));
        Assert.True(imports.Recognises(Ledger, new SdkRepositoryIdentity("812734", "main")));
        Assert.True(new SdkContractImports([]).Recognises(Payments, new SdkRepositoryIdentity("7", "main")));
    }

    // A pass looks for a bounded number of commits: the ones after are for the next passes, whichever fail.
    [Fact]
    public async Task A_pass_looks_for_a_bounded_number_of_commits_and_never_twice_for_one_that_stands()
    {
        var clock = new Microsoft.Extensions.Time.Testing.FakeTimeProvider();
        var told = new List<string>();
        var searches = new SdkContractSearches(clock, told.Add);
        var origins = new Searched();
        ApiIdentity[] apis = [.. Enumerable.Range(0, 5).Select(number => ApiIdentity.Of("api-" + number, "1.0.0"))];

        async Task PassAsync()
        {
            var pass = new SdkContractSourcesOfAPass(new InForce(), origins, new RepositoriesKnownBy("812734"), searches, most: 2);
            foreach (var api in apis)
            {
                await Record.ExceptionAsync(() => pass.OriginOfAsync(api, Token));
            }
        }

        origins.Absent.Add("api-0");
        origins.Failing.Add("api-1");
        await PassAsync();
        Assert.Equal(["api-0", "api-1"], origins.Asked);
        await PassAsync();
        Assert.Equal(["api-0", "api-1", "api-1", "api-2"], origins.Asked);
        origins.Failing.Clear();
        await PassAsync();
        await PassAsync();
        await PassAsync();
        Assert.Equal(["api-0", "api-1", "api-1", "api-2", "api-1", "api-3", "api-4"], origins.Asked);
        Assert.Contains("api-0", Assert.Single(told), StringComparison.Ordinal);

        clock.Advance(SdkContractSearches.Rest);
        await PassAsync();
        Assert.Equal(["api-0", "api-1"], origins.Asked.TakeLast(2));
        Assert.Single(told);
        var next = new SdkContractSourcesOfAPass(new InForce(), origins, new RepositoriesKnownBy("812734"), searches);
        Assert.Null(await next.OriginOfAsync(ApiIdentity.Of("api-0", "2.0.0\n"), Token));
        Assert.Equal(2, told.Count);
        Assert.DoesNotContain('\n', told[1]);
    }

    // One reading of Microcks for all the APIs of a pass, its failure too.
    [Fact]
    public async Task A_pass_reads_once_what_Microcks_imports()
    {
        var microcks = new MicrocksImports([new PublishedContractFile(Contracts, Source.Path.Value, "main")]);
        var origins = new ForgeSdkContractOrigins(new Dictionary<Forge, ISdkContractForge> { [Forge.GitHub] = new Commits((Hash, "2.4.0")) }, microcks, Declared());

        Assert.NotNull(await origins.OriginOfAsync(ApiIdentity.Of("acme-payments", "2.4.0"), Token));
        Assert.Null(await origins.OriginOfAsync(ApiIdentity.Of("acme-payments", "2.5.0"), Token));

        Assert.Equal(1, microcks.Read);
    }

    [Fact]
    public void The_first_repository_of_a_pass_changes_with_the_pass()
    {
        SdkRepository[] given = [.. Enumerable.Range(0, 3).Select(number => new SdkRepository(new SdkTarget(new ApiName("api-" + number), ClientLanguage.CSharp), new RepositoryName(Forge.GitHub, "o/r" + number)))];
        IEnumerable<string> TurnOf(byte first) => new SdkRepositories(given).InTurnFor(new PassId(new Guid([first, .. new byte[15]]))).Select(repository => repository.Target.Api.Value);

        Assert.Equal(["api-0", "api-1", "api-2"], TurnOf(3));
        Assert.Equal(["api-1", "api-2", "api-0"], TurnOf(1));
        Assert.Equal(["api-2", "api-0", "api-1"], TurnOf(5));
        Assert.Empty(SdkRepositories.None.InTurnFor(PassId.New()));
    }

    [Fact]
    public async Task A_repository_taken_back_meanwhile_is_not_started()
    {
        var handler = new RequestSdkRegenerationHandler(new FileSdkRepositories(folder), NeverInitialised.Repositories, new ForgeSdkRegenerations(new Dictionary<Forge, ISdkContractForge>()));

        await handler.HandleAsync(Imported(Payments, "2.4.0", Hash), Token);
    }

    [Fact]
    public async Task A_forge_Foundry_does_not_start_the_CI_of_is_named()
    {
        var regenerations = new ForgeSdkRegenerations(new Dictionary<Forge, ISdkContractForge>());

        Assert.Equal(Forge.GitHub, (await Assert.ThrowsAsync<SdkRepositoryForgeNotServedException>(() => regenerations.RequestAsync(new SdkRepository(Payments, Contracts), Imported(Payments, "2.4.0", Hash).Revision, Token))).Forge);
    }

    // A run of a CI is never read as a person, even one of the owner team.
    [Fact]
    public async Task The_CI_of_a_repository_the_application_no_longer_reads_is_refused()
    {
        var repositories = new FileSdkRepositories(folder);
        await repositories.RecordAsync(new SdkRepositoryId(Guid.NewGuid()), new SdkRepository(Payments, new RepositoryName(Forge.GitHub, "payments-team/payments-sdk")), Token);
        var identities = new ForgeSdkRepositoryIdentities(repositories, new Dictionary<Forge, ISdkContractForge>(), new AccessSdkPipelineRevocations(new RevokedSdkPipelines(new PipelineTrustJournal(new FilePipelineTrustLines(folder)))));
        var run = new PipelineRun("812734", new PipelineTrigger("refs/heads/main", "schedule"));
        var read = new ReadSdkContractUseCase(identities, SignedInUser.MemberOf("payments-team"), new EveryTeam(), Journal(false), new InForce());

        await Assert.ThrowsAsync<SdkContractReservedException>(() => read.HandleAsync(new ReadSdkContractQuery(Payments, run), Token));
        await Assert.ThrowsAsync<SdkContractNotImportedException>(() => read.HandleAsync(new ReadSdkContractQuery(Payments, null), Token));
    }

    [Theory]
    [InlineData("https://api.github.com", "https://token.actions.githubusercontent.com")]
    [InlineData("https://github.example/api/v3", "https://github.example/_services/token")]
    [InlineData("https://api.github.com/", "https://token.actions.githubusercontent.com")]
    [InlineData("https://API.GitHub.com", "https://token.actions.githubusercontent.com")]
    [InlineData("https://api.octocorp.ghe.com", "https://token.actions.octocorp.ghe.com")]
    [InlineData("https://github.example:8443/api/v3/", "https://github.example:8443/_services/token")]
    [InlineData("", "https://token.actions.githubusercontent.com")]
    public void The_issuer_of_the_workflows_is_that_of_the_GitHub_Foundry_reads(string api, string issuer) =>
        Assert.Equal(new GitHubWorkflows(issuer, "https://foundry.acme.example"), GitHubWorkflows.Of(Settings(("foundry.public-url", " https://foundry.acme.example/ "), ("foundry.github.url", api), ("foundry.github-app.id", "1"))));

    // The identifiers of another GitHub name other repositories: an address that is of none is never read as github.com.
    [Theory]
    [InlineData("https://github.example")]
    [InlineData("https://github.example/api")]
    [InlineData("https://proxy.example/github/api/v3")]
    [InlineData("https://ghe.com")]
    [InlineData("https://api.ghe.com")]
    [InlineData("https://api.a.b.ghe.com")]
    [InlineData("https://api.octocorp.ghe.com.evil.example")]
    [InlineData("https://api.github.com:8443")]
    [InlineData("https://api.github.com/v4")]
    public void A_GitHub_whose_issuer_cannot_be_told_stops_the_start_unless_it_is_written(string api)
    {
        (string, string)[] settings = [("foundry.public-url", "https://foundry.acme.example"), ("foundry.github.url", api), ("foundry.github-app.id", "1")];

        Assert.Contains("foundry.github.actions-issuer", Assert.Throws<ArgumentException>(() => GitHubWorkflows.Of(Settings(settings))).Message, StringComparison.Ordinal);
        Assert.Equal("https://token.actions.githubusercontent.com/octocat-inc",
            GitHubWorkflows.Of(Settings([.. settings, ("foundry.github.actions-issuer", "https://token.actions.githubusercontent.com/octocat-inc/")]))?.Issuer);
        Assert.Contains("foundry.github.actions-issuer",
            Assert.Throws<ArgumentException>(() => GitHubWorkflows.Of(Settings([.. settings, ("foundry.github.actions-issuer", "http://issuer.example")]))).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_a_public_address_or_a_GitHub_App_no_workflow_is_known()
    {
        Assert.Null(GitHubWorkflows.Of(Settings(("foundry.github-app.id", "1"))));
        Assert.Null(GitHubWorkflows.Of(Settings(("foundry.public-url", " "), ("foundry.github-app.id", "1"))));
        Assert.Null(GitHubWorkflows.Of(Settings(("foundry.public-url", "https://foundry.acme.example"))));
    }

    [Theory]
    [InlineData("foundry.acme.example")]
    [InlineData("http://foundry.acme.example")]
    [InlineData("https://foundry.acme.example/?a=b")]
    [InlineData("https://foundry.acme.example/#a")]
    [InlineData("https://user@foundry.acme.example/")]
    public void A_public_address_no_token_may_travel_to_stops_the_start(string address) =>
        Assert.Contains("foundry.public-url", Assert.Throws<ArgumentException>(() => GitHubWorkflows.AddressOf(Settings(("foundry.public-url", address)))).Message, StringComparison.Ordinal);

    [Theory]
    [InlineData(null, "{}", ".config/dotnet-tools.json")]
    [InlineData("""{"tools":{}}""", "{}", ".config/dotnet-tools.json")]
    [InlineData("[]", "{}", ".config/dotnet-tools.json")]
    [InlineData("""{"tools":{"microsoft.openapi.kiota":{"version":"1.35.0"}}}""", null, ".foundry/manifest.json")]
    [InlineData("""{"tools":{"microsoft.openapi.kiota":{"version":"1.35.0"}}}""", "<<<<<<< HEAD", ".foundry/manifest.json")]
    [InlineData("""{"tools":{"microsoft.openapi.kiota":{"version":"1.35.0"}}}""", """{"api":"a","api":"b"}""", ".foundry/manifest.json")]
    [InlineData("""{"tools":{"microsoft.openapi.kiota":{"version":"1.35.0"}}}""", """{"api":"a","language":"csharp","contract":"1","generator":"kiota"}""", ".foundry/manifest.json")]
    public async Task A_folder_that_is_no_SDK_repository_is_refused_naming_the_file(string? tools, string? manifest, string named)
    {
        Write(".config/dotnet-tools.json", tools);
        Write(".foundry/manifest.json", manifest);

        Assert.Equal(named, (await Assert.ThrowsAsync<SdkManifestUnreadableException>(() => new SdkCheckoutFolder(folder).ReadAsync(Token))).File);
    }

    // A client is generated in Python, an SDK repository is not.
    [Fact]
    public void A_manifest_in_a_language_no_SDK_is_given_in_is_refused() =>
        Assert.Equal("python", Assert.Throws<ClientLanguageNotAvailableException>(() =>
            SdkManifestJson.HeldOf("""{"api":"a","language":"python","contract":"1","generator":{"name":"kiota","version":"1.35.0"}}""")).Language);

    [Fact]
    public void An_SDK_is_up_to_date_when_its_code_is_of_this_version_by_the_Kiota_it_pins()
    {
        var held = new SdkBuild(ApiIdentity.Of("acme-payments", "2.4.0"), GeneratorVersion.Of("1.35.0"));

        Assert.True(new SdkCheckout(held, new SdkToolchain(ClientLanguage.CSharp, GeneratorVersion.Of("1.35.0"))).IsOn(new ApiVersion("2.4.0")));
        Assert.False(new SdkCheckout(held, new SdkToolchain(ClientLanguage.CSharp, GeneratorVersion.Of("1.35.0"))).IsOn(new ApiVersion("2.5.0")));
        Assert.False(new SdkCheckout(held, new SdkToolchain(ClientLanguage.CSharp, GeneratorVersion.Of("1.36.0"))).IsOn(new ApiVersion("2.4.0")));
    }

    // Refused before anything is asked of Foundry: what is generated would be the code of another API.
    [Fact]
    public async Task The_SDK_of_another_API_is_not_regenerated()
    {
        var foundry = new Imported240();

        var refused = await Assert.ThrowsAsync<SdkCheckoutOfAnotherApiException>(() =>
            new PlanSdkRegenerationUseCase(new CheckoutOf(Ledger.Api), foundry, new Installed("1.35.0"), Releases).HandleAsync(new PlanSdkRegenerationQuery(Payments.Api), Token));

        Assert.Equal((Payments.Api, Ledger.Api), (refused.Asked, refused.Held));
        Assert.Empty(foundry.Asked);
    }

    // Another Kiota than the one the repository pins would write what its own check refuses.
    [Theory]
    [InlineData("1.36.0")]
    [InlineData(null)]
    public async Task Only_the_Kiota_the_repository_pins_regenerates_it(string? installed)
    {
        var foundry = new Imported240();

        var refused = await Assert.ThrowsAsync<ClientGeneratorMissingException>(() =>
            new PlanSdkRegenerationUseCase(new CheckoutOf(Payments.Api), foundry, new Installed(installed), Releases).HandleAsync(new PlanSdkRegenerationQuery(Payments.Api), Token));

        Assert.Equal("1.35.0", refused.Expected.Value);
        Assert.Equal(["described"], foundry.Asked);
    }

    [Fact]
    public void Without_an_address_of_Microcks_the_mock_of_a_contract_is_not_known() =>
        Assert.Null(new ContractsInForce(new KeptApis(), new MigrationGuides.KeptReviews(), null).MockOf(ApiIdentity.Of("acme-payments", "2.4.0")));

    // Kept with each line of the journal: its form does not change.
    [Fact]
    public void An_import_is_identified_by_its_pass_its_API_and_its_language() => Assert.Equal(
        "0000000000000000000000000000002a:acme-payments:csharp", new SdkContractImportId(new PassId(new Guid("00000000-0000-0000-0000-00000000002a")), Payments).Text);

    [Theory]
    [InlineData("src/AcmePayments.Client")]
    [InlineData("contract")]
    [InlineData(".foundry/manifest.json")]
    [InlineData("CHANGELOG.md")]
    [InlineData("src/AcmePayments.Client/AcmePayments.Client.csproj")]
    public async Task A_link_is_refused_before_anything_is_written(string link)
    {
        var elsewhere = Directory.CreateDirectory(Path.Combine(folder, "elsewhere")).FullName;
        var repository = Directory.CreateDirectory(Path.Combine(folder, "repository")).FullName;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(repository, link))!);
        File.CreateSymbolicLink(Path.Combine(repository, link), elsewhere);
        var plan = new SdkRegenerationPlanViewModel(new SdkContractViewModel("acme-payments", "2.4.0", Contracts.Value, Hash, "http://mock"), "1.35.0");

        var refused = await Assert.ThrowsAsync<ClientFolderLinkedException>(() => new SdkCheckoutFolder(repository)
            .WriteAsync(new SdkGeneratedPlan(plan, new SdkContract(ApiIdentity.Of("acme-payments", "2.4.0"), "openapi: 3.0.0\n"), new SdkRelease(new SdkVersions(SdkVersion.First), SdkChanges.Of([]))), new SdkFiles([]), null, "http://foundry", Token));

        Assert.Equal(link, refused.Link);
        Assert.Empty(Directory.EnumerateFileSystemEntries(elsewhere));
    }

    // A manifest written before the contract was one of the generated files says so from then on; what it does not know stays.
    [Fact]
    public void A_manifest_of_a_first_initialisation_gives_the_contract_to_the_regeneration()
    {
        const string Before = """{"api":"acme-payments","language":"csharp","contract":"2.3.0","generator":{"name":"kiota","version":"1.34.0"},"team":"x","files":[{"path":"contract/acme-payments.yaml","owner":"createdOnce"},{"path":"README.md","owner":"createdOnce"},{"path":"CHANGELOG.md","owner":"createdOnce"}]}""";
        var plan = new SdkRegenerationPlanViewModel(new SdkContractViewModel("acme-payments", "2.4.0", Contracts.Value, Hash, "http://mock"), "1.35.0");

        var after = System.Text.Json.Nodes.JsonNode.Parse(SdkManifestJson.Regenerated(Before, plan, new SdkReleaseHeld("1.1.0", ["Contrat `acme-payments` `2.4.0`."])))!;

        Assert.Equal(("2.4.0", "1.35.0", "x", Hash), (after["contract"]!.GetValue<string>(), after["generator"]!["version"]!.GetValue<string>(), after["team"]!.GetValue<string>(), after["source"]!["commit"]!.GetValue<string>()));
        Assert.Equal([null, null, "entry"], after["files"]!.AsArray().Select(file => file!["regeneration"]?.GetValue<string>()));
        Assert.Equal(["generated", "createdOnce", "createdOnce"], after["files"]!.AsArray().Select(file => file!["owner"]!.GetValue<string>()));
    }

    /// <summary>Never read: what is asked is refused before.</summary>
    private static ISdkReleasesGateway Releases => ClientGenerationModule.ReleasesOf(new SdkWorkingCopy("nowhere"));

    private static SdkContractImported Imported(SdkTarget target, string version, string commit) =>
        new(new KnownSdk(target, "812734"), new ContractRevision(new ApiVersion(version), new ContractOrigin(Source, new ContractCommit(commit))));

    private ISdkContractImportJournalGateway Journal(bool database) => database
        ? new DatabaseSdkContractImports(new SqliteStateDatabase(File.Exists(Path.Combine(folder, "applied")) ? Applied() : Apply()), TimeProvider.System)
        : new FileSdkContractImports(folder, TimeProvider.System);

    private string Apply()
    {
        var file = SqliteSchema.AppliedIn(folder);
        File.WriteAllText(Path.Combine(folder, "applied"), file);
        return file;
    }

    private string Applied() => File.ReadAllText(Path.Combine(folder, "applied"));

    private static ContractIdentities Declared() => new(new YamlContractShapes());

    /// <summary>What a pass reads, the SDK repositories known by one identifier.</summary>
    private static SdkContractSourcesOfAPass Pass(ISdkContractOriginsGateway origins, SdkContractSearches searches) => new(new InForce(), origins, new RepositoriesKnownBy("812734"), searches);

    private static ForgeSdkContractOrigins Origins(ISdkContractForge forge, IReadOnlyList<PublishedContractFile>? files = null) =>
        new(new Dictionary<Forge, ISdkContractForge> { [Forge.GitHub] = forge }, new MicrocksImports(files ?? [new PublishedContractFile(Contracts, Source.Path.Value, "main")]), Declared());

    private static IConfiguration Settings(params (string Name, string Value)[] settings) =>
        new ConfigurationBuilder().AddInMemoryCollection(settings.Select(setting => KeyValuePair.Create(setting.Name.Replace('.', ':'), (string?)setting.Value))).Build();

    private void Write(string path, string? content)
    {
        if (content is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, path))!);
            File.WriteAllText(Path.Combine(folder, path), content);
        }
    }

    /// <summary>The APIs acme-payments 2.4.0, 2.5.0 and 2.6.0 as Microcks imports them from these files; Microcks silent without any list.</summary>
    private sealed class MicrocksImports(IReadOnlyList<PublishedContractFile>? files) : IDesignOwnedApis
    {
        public int Read { get; private set; }

        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ImportedAsync(CancellationToken cancellationToken) => ++Read > 0 && files is null
            ? throw new MicrocksUnavailableException()
            : ValueTask.FromResult<IReadOnlyList<PublishedOwnedApi>>([.. ((string[])["2.4.0", "2.5.0", "2.6.0"]).Select(version =>
                new PublishedOwnedApi(ApiIdentity.Of("acme-payments", version), ApiOwner.Common(), [], PublishedApiProtocol.Rest, null, []) { ContractFiles = files! })]);

        public ValueTask<IReadOnlyList<PublishedOwnedApi>> ServedAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>The commits of the contract, the most recent first, each with the version its text declares.</summary>
    private sealed class Commits(params (string Commit, string Version)[] commits) : ISdkContractForge
    {
        public Task<IReadOnlyList<ContractCommit>> CommitsOfAsync(ContractSource source, string? revision, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ContractCommit>>([.. commits.Select(commit => new ContractCommit(commit.Commit))]);

        public Task<byte[]?> FileAtAsync(ContractOrigin origin, CancellationToken cancellationToken) =>
            Task.FromResult<byte[]?>(Encoding.UTF8.GetBytes("openapi: 3.0.3\ninfo:\n  title: acme-payments\n  version: \"" + commits.Single(commit => commit.Commit == origin.Commit.Value).Version + "\"\npaths: {}\n"));

        public Task StartAsync(SdkRepository repository, ContractRevision contract, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SdkRepositoryIdentity?> IdentityOfAsync(RepositoryName repository, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class InForce : ISdkContractsInForce
    {
        public Task<ApiVersion?> VersionOfAsync(ApiName api, CancellationToken cancellationToken) => Task.FromResult<ApiVersion?>(new ApiVersion("2.4.0"));

        public Task<IReadOnlyList<SdkGuidedChangeViewModel>> GuidedChangesOfAsync(ApiIdentity api, CancellationToken cancellationToken) => throw new NotSupportedException();

        public string MockOf(ApiIdentity api) => throw new NotSupportedException();
    }

    private sealed class FailingFor(ApiName failing) : ISdkContractOriginsGateway
    {
        public Task<ContractOrigin?> OriginOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            api.Name == failing ? throw new SdkRepositoryForgeUnavailableException(Forge.GitHub) : Task.FromResult<ContractOrigin?>(new ContractOrigin(Source, new ContractCommit(Hash)));

        public Task<SdkContractFile?> FileAtAsync(ContractOrigin origin, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>The commit of every API, asked in order; none for those absent, a failure for those failing.</summary>
    private sealed class Searched : ISdkContractOriginsGateway
    {
        public List<string> Asked { get; } = [];

        public HashSet<string> Absent { get; } = [];

        public HashSet<string> Failing { get; } = [];

        public Task<ContractOrigin?> OriginOfAsync(ApiIdentity api, CancellationToken cancellationToken)
        {
            Asked.Add(api.Name.Value);
            return Failing.Contains(api.Name.Value) ? throw new SdkRepositoryForgeUnavailableException(Forge.GitHub)
                : Task.FromResult<ContractOrigin?>(Absent.Contains(api.Name.Value) ? null : new ContractOrigin(Source, new ContractCommit(Hash)));
        }

        public Task<SdkContractFile?> FileAtAsync(ContractOrigin origin, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>What the forge knows every SDK repository by; nothing for « gone ».</summary>
    private sealed class RepositoriesKnownBy(string id) : ISdkRepositoryIdentitiesGateway
    {
        public Task<SdkRepositoryIdentity?> ServingAsync(SdkTarget target, CancellationToken cancellationToken) => Task.FromResult(id == "gone" ? null : new SdkRepositoryIdentity(id, "main"));
    }

    private sealed class Told : IDomainEventPublisher
    {
        public List<SdkContractImported> Imported { get; } = [];

        public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken)
            where TEvent : IDomainEvent
        {
            Imported.Add(Assert.IsType<SdkContractImported>(domainEvent));
            return Task.CompletedTask;
        }
    }

    private sealed class EveryTeam : ISdkApiOwners
    {
        public Task<TeamSpaceId?> OwnerTeamOfAsync(ApiName api, IReadOnlyCollection<TeamSpaceId> teams, CancellationToken cancellationToken) => Task.FromResult(teams.FirstOrDefault());
    }

    /// <summary>The repository of the SDK of this API, generated from 2.3.0 by Kiota 1.35.0.</summary>
    private sealed class CheckoutOf(ApiName api) : ISdkCheckoutGateway
    {
        public Task<SdkCheckout> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(new SdkCheckout(
            new SdkBuild(new ApiIdentity(api, new ApiVersion("2.3.0")), GeneratorVersion.Of("1.35.0")), new SdkToolchain(ClientLanguage.CSharp, GeneratorVersion.Of("1.35.0"))));
    }

    private sealed class Installed(string? version) : IInstalledClientGeneratorGateway
    {
        public Task<GeneratorVersion?> VersionAsync(CancellationToken cancellationToken) => Task.FromResult(version is null ? null : GeneratorVersion.Of(version));
    }

    /// <summary>Foundry, which followed acme-payments 2.4.0, and what it was asked.</summary>
    private sealed class Imported240 : IImportedSdkContractsGateway
    {
        public List<string> Asked { get; } = [];

        public Task<SdkContractViewModel> DescribedAsync(SdkTarget target, ContractReference? reference, CancellationToken cancellationToken)
        {
            Asked.Add("described");
            return Task.FromResult(new SdkContractViewModel(target.Api.Value, "2.4.0", Contracts.Value, Hash, "http://microcks.local/rest/acme-payments/2.4.0"));
        }

        public Task<SdkContract> ContractAsync(SdkTarget target, SdkContractViewModel described, CancellationToken cancellationToken)
        {
            Asked.Add("text");
            return Task.FromResult(new SdkContract(ApiIdentity.Of(described.Api, described.Version), "openapi: 3.0.3"));
        }
    }
}
