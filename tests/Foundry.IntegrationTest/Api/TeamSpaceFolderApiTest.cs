using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Foundry.Application.Access;
using Foundry.Application.Proposal;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The caller's team folder as the Context and Settings screens edit it (EP-014-S02, E5.3, E4.2, E4.7, PRD §19) through the
/// host: <c>/api/team-folder</c>, read from <c>team-spaces/payments-qa-team</c> on disk, never written; each change only
/// previewed, or opened as a pull request onto a repository the team space reaches. The real host reads the repositories a team
/// folder allows but has no forge: the pull requests open on doubles.
/// </summary>
public sealed class TeamSpaceFolderApiTest(TeamSpaceHost host, TeamSpaceDoublesHost doubles) : IClassFixture<TeamSpaceHost>, IClassFixture<TeamSpaceDoublesHost>
{
    private const string Claire = "payments-qa-team";
    private const string PastryNames = "name\nMillefeuille\nEclair\nReligieuse\n";

    [Fact]
    public async Task The_team_folder_is_listed_as_it_is_on_disk()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/team-folder", Claire);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var folder = await response.JsonAsync();
        Assert.Equal(["iban-fr.csv", "pastry-names.csv", "postal-codes-fr.csv", "test-logins.yaml"], folder.GetProperty("dictionaries").Strings("name"));
        var pastries = folder.GetProperty("dictionaries")[1];
        Assert.Equal(("name", 3, PastryNames), (pastries.GetProperty("field").GetString(), pastries.GetProperty("values").GetInt32(), pastries.GetProperty("text").GetString()));
        Assert.Equal(("0.80", true), (folder.GetProperty("confidenceThreshold").GetString(), folder.GetProperty("confidenceThresholdValid").GetBoolean()));
        Assert.Equal("""[{"forge":"github","name":"payments/order-api"}]""", folder.GetProperty("repositories").GetRawText());
    }

    [Fact]
    public async Task The_repositories_a_team_folder_allows_and_an_administrator_bound_are_listed()
    {
        using var response = await doubles.SendAsync(HttpMethod.Get, "/api/team-folder", Claire);

        Assert.Equal("""[{"forge":"github","name":"payments/order-api"}]""", (await response.JsonAsync()).GetProperty("repositories").GetRawText());
    }

    [Fact]
    public async Task Adding_Paris_Brest_previews_a_pull_request_that_adds_that_line_only()
    {
        using var response = await Preview("dictionaries/pastry-names.csv", new { text = PastryNames + "Paris-Brest\n" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var preview = await response.JsonAsync();
        Assert.Equal((".foundry/dictionaries/pastry-names.csv", 1, 0), (preview.GetProperty("path").GetString(), preview.GetProperty("addedLines").GetInt32(), preview.GetProperty("removedLines").GetInt32()));
        Assert.Equal(
            """[{"kind":"UNCHANGED","text":"name"},{"kind":"UNCHANGED","text":"Millefeuille"},{"kind":"UNCHANGED","text":"Eclair"},{"kind":"UNCHANGED","text":"Religieuse"},{"kind":"ADDED","text":"Paris-Brest"}]""",
            preview.GetProperty("diff").GetRawText());
        Assert.Equal("Modifier .foundry/dictionaries/pastry-names.csv", preview.GetProperty("title").GetString());
        Assert.Equal("Modifié dans Foundry par nadia : 1 ligne ajoutée, aucune retirée.", preview.GetProperty("body").GetString());
        Assert.StartsWith("foundry/pastry-names-", preview.GetProperty("branch").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_test_password_in_a_team_dictionary_is_flagged_in_the_language_of_the_request()
    {
        using var response = await Preview("dictionaries/test-logins.yaml", new { text = "user.password:\n  - <password>\n  - Test1234!\n" }, "en");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var flag = (await response.JsonAsync()).GetProperty("flags")[0];
        Assert.Equal(("SecretSuspected", ".foundry/dictionaries/test-logins.yaml", "password"),
            (flag.GetProperty("reason").GetString(), flag.GetProperty("path").GetString(), flag.GetProperty("detail").GetString()));
        Assert.StartsWith(".foundry/dictionaries/test-logins.yaml holds a value", flag.GetProperty("message").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Another_teams_dictionary_is_not_found_like_an_absent_one()
    {
        using var other = await Preview("dictionaries/vat-numbers.yaml", new { text = "vatNumber:\n  - FR40303265045\n" });
        using var climbing = await Preview("dictionaries/..%2F..%2Fpayments-team%2F.foundry%2Fdictionaries%2Fpastry-names.csv", new { text = PastryNames });
        using var blank = await Preview("dictionaries/%20", new { text = PastryNames });

        var refusal = await other.AssertRefusedAsync(HttpStatusCode.NotFound, "DictionaryNotFound");
        Assert.Equal("dictionnaire vat-numbers.yaml introuvable dans .foundry/dictionaries", refusal.GetProperty("detail").GetString());
        await climbing.AssertRefusedAsync(HttpStatusCode.NotFound, "DictionaryNotFound");
        await blank.AssertRefusedAsync(HttpStatusCode.NotFound, "DictionaryNotFound");
    }

    [Fact]
    public async Task Raising_the_threshold_to_0_90_previews_one_line_changed_of_the_configuration()
    {
        using var response = await Preview("confidence-threshold", new { threshold = "0.90" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var preview = await response.JsonAsync();
        Assert.Equal(".foundry/config.yaml", preview.GetProperty("path").GetString());
        Assert.Equal(["confidenceThreshold: 0.80", "confidenceThreshold: 0.90"],
            [.. preview.GetProperty("diff").EnumerateArray().Where(line => line.GetProperty("kind").GetString() != "UNCHANGED").Select(line => line.GetProperty("text").GetString())]);
    }

    [Fact]
    public async Task Edits_a_generation_could_not_read_are_refused()
    {
        using var outOfRange = await Preview("confidence-threshold", new { threshold = "1.5" });
        using var unchanged = await Preview("confidence-threshold", new { threshold = "0.8" });
        using var emptyLine = await Preview("dictionaries/postal-codes-fr.csv", new { text = "address.zip\n75001\n\n75002\n" });

        var refusal = await outOfRange.AssertRefusedAsync(HttpStatusCode.UnprocessableEntity, "ConfidenceThresholdInvalid");
        Assert.Equal("seuil de confiance 1.5 invalide : un nombre décimal de 0 à 1, avec au plus deux décimales", refusal.GetProperty("detail").GetString());
        await unchanged.AssertRefusedAsync(HttpStatusCode.UnprocessableEntity, "TeamFolderUnchanged");
        await emptyLine.AssertRefusedAsync(HttpStatusCode.UnprocessableEntity, "DictionaryLineEmpty");
    }

    [Fact]
    public async Task A_pull_request_opens_onto_a_repository_the_team_space_reaches_with_its_address_as_location()
    {
        using var response = await doubles.SendAsync(HttpMethod.Post, "/api/team-folder/confidence-threshold/pull-request", Claire,
            new { threshold = "0.90", repository = "payments/order-api", @base = "main" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(new Uri("https://github.com/payments/order-api/pull/43"), response.Headers.Location);
        var opened = await response.JsonAsync();
        Assert.Equal("https://github.com/payments/order-api/pull/43", opened.GetProperty("address").GetString());
        Assert.StartsWith("foundry/config-", opened.GetProperty("branch").GetString(), StringComparison.Ordinal);
    }

    // E5.3, E4.2, E4.7: a dictionary, the settings and a learned value open their pull requests the same way
    [Fact]
    public async Task A_dictionary_the_settings_and_a_learned_value_each_open_a_pull_request_onto_the_repository_the_team_space_reaches()
    {
        doubles.Memory.Confirm("payments-qa-team", "customer.id", "CUS-20003", "proposal-4", "proposal-5", "proposal-6");

        using var dictionary = await doubles.SendAsync(HttpMethod.Post, "/api/team-folder/dictionaries/pastry-names.csv/pull-request", Claire,
            new { text = PastryNames + "Paris-Brest\n", repository = "payments/order-api", @base = "main" });
        using var settings = await doubles.SendAsync(HttpMethod.Post, "/api/team-folder/settings/pull-request", await doubles.AdministratorsOfAsync(Claire),
            new { language = "en", repository = "payments/order-api", @base = "main" });
        using var memory = await doubles.SendAsync(HttpMethod.Post, "/api/team-folder/memory/pull-request", Claire,
            new { field = "customer.id", value = "CUS-20003", repository = "payments/order-api", @base = "main" });

        foreach (var opened in new[] { dictionary, settings, memory })
        {
            Assert.Equal(HttpStatusCode.Created, opened.StatusCode);
            Assert.StartsWith("https://github.com/payments/order-api/pull/", (await opened.JsonAsync()).GetProperty("address").GetString(), StringComparison.Ordinal);
        }
    }

    public static TheoryData<string, string, string> Changes() => new()
    {
        { "dictionaries/pastry-names.csv", """{"text":"name\nParis-Brest\n"}""", ".foundry/dictionaries/pastry-names.csv" },
        { "confidence-threshold", """{"threshold":"0.91"}""", ".foundry/config.yaml" },
        { "settings", """{"language":"en"}""", ".foundry/config.yaml" },
        { "memory", """{"field":"customer.id","value":"CUS-20004"}""", ".foundry/memory/customers.yaml" },
    };

    // #1206: what an agent shows the person before it asks for the change
    [Theory]
    [MemberData(nameof(Changes))]
    public async Task A_pull_request_is_tried_without_being_opened(string change, string edit, string path)
    {
        doubles.Memory.Confirm("payments-qa-team", "customer.id", "CUS-20004", "proposal-4", "proposal-5", "proposal-6");
        var body = JsonNode.Parse(edit)!.AsObject();
        (body["repository"], body["base"]) = ("payments/order-api", "main");
        var before = doubles.PullRequests.Count;

        using var tried = await doubles.SendAsync(HttpMethod.Post, $"/api/team-folder/{change}/pull-request?dryRun=true", await doubles.AdministratorsOfAsync(Claire), body);

        Assert.Equal(HttpStatusCode.OK, tried.StatusCode);
        var shown = await tried.JsonAsync();
        Assert.Equal(path, shown.GetProperty("path").GetString());
        Assert.StartsWith("foundry/", shown.GetProperty("branch").GetString(), StringComparison.Ordinal);
        Assert.NotEqual("", shown.GetProperty("title").GetString());
        Assert.Equal(before, doubles.PullRequests.Count);
    }

    [Theory]
    [MemberData(nameof(Changes))]
    public async Task A_try_is_refused_as_the_change_would_be_on_a_repository_the_team_space_does_not_reach(string change, string edit, string file)
    {
        doubles.Memory.Confirm("payments-qa-team", "customer.id", "CUS-20004", "proposal-4", "proposal-5", "proposal-6");
        var administrators = await doubles.AdministratorsOfAsync(Claire);
        var body = JsonNode.Parse(edit)!.AsObject();
        (body["repository"], body["base"]) = ("claims/claims-api", "main");

        using var tried = await doubles.SendAsync(HttpMethod.Post, $"/api/team-folder/{change}/pull-request?dryRun=true", administrators, body);
        using var asked = await doubles.SendAsync(HttpMethod.Post, $"/api/team-folder/{change}/pull-request", administrators, body);

        await tried.AssertRefusedAsync(HttpStatusCode.NotFound, "ForgeRepositoryNotFound");
        Assert.Equal(await tried.TextAsync(), await asked.TextAsync());
        Assert.DoesNotContain(file, await tried.TextAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_try_warns_of_a_test_password_in_the_language_of_the_request()
    {
        using var tried = await doubles.SendAsync(HttpMethod.Post, "/api/team-folder/dictionaries/test-logins.yaml/pull-request?dryRun=true", Claire,
            new { text = "user.password:\n  - Test1234!\n", repository = "payments/order-api", @base = "main" }, "en");
        using var preview = await doubles.SendAsync(HttpMethod.Post, "/api/team-folder/dictionaries/test-logins.yaml/preview", Claire,
            new { text = "user.password:\n  - Test1234!\n" }, "en");

        Assert.Equal((HttpStatusCode.OK, await preview.TextAsync()), (tried.StatusCode, await tried.TextAsync()));
        Assert.Contains("password", Assert.Single((await tried.JsonAsync()).GetProperty("flags").EnumerateArray()).GetRawText(), StringComparison.Ordinal);
    }

    /// <summary>Once asked, the pull request opens even when nobody waits for it any more.</summary>
    [Fact]
    public async Task A_pull_request_opens_though_the_caller_leaves()
    {
        using CancellationTokenSource leaves = new();
        var before = doubles.PullRequests.Count;
        doubles.WhileChecking = leaves.CancelAsync;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => KeyedAsync(null, null, leaves.Token));

        Assert.True(SpinWait.SpinUntil(() => doubles.PullRequests.Count > before, TimeSpan.FromSeconds(10)), "the pull request was not opened");
    }

    /// <summary>A try makes nothing: the key it carries is still free for the change itself.</summary>
    [Fact]
    public async Task The_change_is_made_with_the_key_of_its_try()
    {
        using var tried = await KeyedAsync("?dryRun=true", "the-key-of-a-try", Stop);
        using var made = await KeyedAsync("?dryRun=false", "the-key-of-a-try", Stop);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.Created), (tried.StatusCode, made.StatusCode));
    }

    // « ?dryRun » alone is how a flag is often written: who meant to try opens nothing
    [Theory]
    [InlineData("?dryRun=maybe", null)]
    [InlineData("?dryRun", null)]
    [InlineData("?dryRun=", null)]
    [InlineData("?dryRun=true&dryRun=false", null)]
    [InlineData("?dryRun=maybe", "the-key-of-a-try-nobody-reads")]
    public async Task A_try_that_says_neither_yes_nor_no_opens_nothing(string query, string? key)
    {
        var before = doubles.PullRequests.Count;

        using var unread = await KeyedAsync(query, key, Stop);

        await unread.AssertMalformedAsync("dryRun");
        Assert.Equal(before, doubles.PullRequests.Count);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    /// <summary>Claire changes the threshold of her team space.</summary>
    private async Task<HttpResponseMessage> KeyedAsync(string? query, string? key, CancellationToken stop)
    {
        using var client = doubles.CreateClient();
        using var call = new HttpRequestMessage(HttpMethod.Post, "/api/team-folder/confidence-threshold/pull-request" + query)
        {
            Content = JsonContent.Create(new { threshold = "0.92", repository = "payments/order-api", @base = "main" }),
        };
        call.Headers.Add(TestIdentity.Header, Claire);
        call.Headers.Add("Idempotency-Key", key is null ? [] : [key]);
        return await client.SendAsync(call, stop);
    }

    [Fact]
    public async Task A_repository_the_team_space_does_not_reach_opens_nothing()
    {
        using var unbound = await doubles.SendAsync(HttpMethod.Post, "/api/team-folder/dictionaries/pastry-names.csv/pull-request", "squatter-team",
            new { text = PastryNames + "Paris-Brest\n", repository = "payments/order-api", @base = "main" });
        using var real = await host.SendAsync(HttpMethod.Post, "/api/team-folder/confidence-threshold/pull-request", "squatter-team",
            new { threshold = "0.90", repository = "payments/order-api", @base = "main" });

        await unbound.AssertRefusedAsync(HttpStatusCode.NotFound, "ForgeRepositoryNotFound");
        await real.AssertRefusedAsync(HttpStatusCode.NotFound, "ForgeRepositoryNotFound");
    }

    [Fact]
    public async Task The_settings_of_the_Settings_screen_are_read_and_previewed()
    {
        var administrators = await host.AdministratorsOfAsync(Claire);
        using var settings = await host.SendAsync(HttpMethod.Get, "/api/team-folder/settings", administrators);
        using var preview = await host.SendAsync(HttpMethod.Post, "/api/team-folder/settings/preview", administrators, new { language = "en" });
        using var invalid = await host.SendAsync(HttpMethod.Post, "/api/team-folder/settings/preview", administrators, new { language = "xx" });

        Assert.Equal("""{"language":"fr","languageValid":true,"retentionDays":"7","retentionValid":true,"retentionMinimum":1,"retentionMaximum":30,"manageable":true}""", await settings.TextAsync());
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.Equal(".foundry/config.yaml", (await preview.JsonAsync()).GetProperty("path").GetString());
        await invalid.AssertRefusedAsync(HttpStatusCode.UnprocessableEntity, "PrLanguageNotSupported");
    }

    // A2.2: the settings of the space ask « Team context: Manage »; a contributor reads them, told that they may not change them
    [Theory]
    [InlineData("preview")]
    [InlineData("pull-request")]
    public async Task A_contributor_reads_the_settings_and_is_refused_their_change_naming_the_missing_right(string route)
    {
        using var settings = await doubles.SendAsync(HttpMethod.Get, "/api/team-folder/settings", Claire);
        using var change = await doubles.SendAsync(HttpMethod.Post, $"/api/team-folder/settings/{route}", Claire,
            new { language = "en", repository = "payments/order-api", @base = "main" }, "en");

        Assert.False((await settings.JsonAsync()).GetProperty("manageable").GetBoolean());
        var refusal = await change.AssertRefusedAsync(HttpStatusCode.Forbidden, "ContextManagementMissing");
        Assert.Contains("Team context: Manage", refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.Equal([Claire], refusal.GetProperty("parameters").Strings());
    }

    [Fact]
    public async Task A_learned_value_the_memory_proposes_is_previewed_as_its_memory_file_and_any_other_is_not_found()
    {
        doubles.Memory.Confirm("payments-qa-team", "customer.id", "CUS-20002", "proposal-1", "proposal-2", "proposal-3");

        using var promoted = await doubles.SendAsync(HttpMethod.Post, "/api/team-folder/memory/preview", Claire, new { field = "customer.id", value = "CUS-20002" }, "fr");
        using var unknown = await Preview("memory", new { field = "customer.id", value = "CUS-99999" });

        Assert.Equal(HttpStatusCode.OK, promoted.StatusCode);
        Assert.Equal(".foundry/memory/customers.yaml", (await promoted.JsonAsync()).GetProperty("path").GetString());
        await unknown.AssertRefusedAsync(HttpStatusCode.NotFound, "LearnedValueNotFound");
    }

    [Fact]
    public async Task A_value_the_traffic_does_not_propose_is_not_found_before_any_pull_request_is_prepared()
    {
        using var preview = await Preview("dictionary-value", new { field = "order.status", value = "SHIPPED" });
        using var open = await host.SendAsync(HttpMethod.Post, "/api/team-folder/dictionary-value/pull-request", Claire,
            new { field = "order.status", value = "SHIPPED", repository = "payments/order-api", @base = "main" });

        var refusal = await preview.AssertRefusedAsync(HttpStatusCode.NotFound, "ObservedValueNotFound");
        Assert.Equal(["order.status", "SHIPPED"], refusal.GetProperty("parameters").Strings());
        await open.AssertRefusedAsync(HttpStatusCode.NotFound, "ObservedValueNotFound");
    }

    [Theory]
    [InlineData("confidence-threshold")]
    [InlineData("dictionaries/postal-codes-fr.csv")]
    [InlineData("memory")]
    [InlineData("settings")]
    public async Task No_pull_request_opens_onto_the_repository_of_another_team(string change)
    {
        using var bound = doubles.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<IRepositoryOwners>(new OfAnotherTeam())));
        using var client = bound.CreateClient();
        using var asked = new HttpRequestMessage(HttpMethod.Post, $"/api/team-folder/{change}/pull-request")
        {
            Content = JsonContent.Create(new { threshold = "0.90", text = "75001\n", language = "fr", field = "order.id", value = "ORD-1", repository = "payments/order-api", @base = "main" }),
        };
        asked.Headers.Add(TestIdentity.Header, await doubles.AdministratorsOfAsync(Claire));

        using var refused = await client.SendAsync(asked, TestContext.Current.CancellationToken);

        await refused.AssertRefusedAsync(HttpStatusCode.Forbidden, "RepositoryOwnedByAnotherTeam");
    }

    [Fact]
    public async Task A_value_asked_without_field_nor_value_names_both()
    {
        using var preview = await Preview("dictionary-value", new { }, "en");

        await preview.AssertMalformedAsync("field", "value");
    }

    [Fact]
    public async Task A_change_sent_without_its_value_is_a_bad_request_naming_what_it_lacks()
    {
        using var dictionary = await Preview("dictionaries/pastry-names.csv", new { });
        using var dictionaryOpened = await host.SendAsync(HttpMethod.Post, "/api/team-folder/dictionaries/pastry-names.csv/pull-request", Claire,
            new { repository = "payments/order-api", @base = "main" });
        using var threshold = await Preview("confidence-threshold", new { });
        using var thresholdOpened = await host.SendAsync(HttpMethod.Post, "/api/team-folder/confidence-threshold/pull-request", Claire,
            new { repository = "payments/order-api", @base = "main" });
        using var memory = await Preview("memory", new { });
        using var memoryOpened = await host.SendAsync(HttpMethod.Post, "/api/team-folder/memory/pull-request", Claire,
            new { field = "customer.id", repository = "payments/order-api", @base = "main" });

        await dictionary.AssertMalformedAsync("text");
        await dictionaryOpened.AssertMalformedAsync("text");
        await threshold.AssertMalformedAsync("threshold");
        await thresholdOpened.AssertMalformedAsync("threshold");
        await memory.AssertMalformedAsync("field", "value");
        await memoryOpened.AssertMalformedAsync("value");
    }

    private Task<HttpResponseMessage> Preview(string change, object body, string language = "fr") =>
        host.SendAsync(HttpMethod.Post, "/api/team-folder/" + change + "/preview", Claire, body, language);

    private sealed class OfAnotherTeam : IRepositoryOwners
    {
        public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) => ValueTask.FromResult(ApiOwner.Of([new TeamSpaceId("orders-team")]));

        public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => ValueTask.FromResult(AssignedApis.None);
    }
}
