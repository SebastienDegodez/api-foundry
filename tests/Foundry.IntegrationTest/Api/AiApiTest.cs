using System.Net;
using System.Text.Json;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The AI engines (EP-014-S03, E4.5): a team space reads the engines the instance enables for it and the one its
/// <c>.foundry/config.yaml</c> chose, never an engine enabled for other team spaces only (§11 Isolation); only an
/// administrator reads the providers and the AI calls of the last thirty days (§11 Audit). An AI setting that cannot be
/// used stops the start, naming it.
/// </summary>
public sealed class AiApiTest(AiApiTest.AiHost host) : IClassFixture<AiApiTest.AiHost>
{
    private const string Administrator = "foundry-admins";

    [Fact]
    public async Task A_team_space_reads_the_engines_enabled_for_it_and_its_choice()
    {
        var (status, engines) = await Get("/api/ai-engines", "openai-team");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("""{"engines":[{"provider":"openai","model":"llama3.1:8b"}],"chosen":"openai"}""", engines.GetRawText());
    }

    [Fact]
    public async Task An_engine_enabled_for_other_team_spaces_only_is_never_listed()
    {
        var (status, engines) = await Get("/api/ai-engines", "payments-team");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("""{"engines":[],"chosen":null}""", engines.GetRawText());
    }

    [Fact]
    public async Task The_administrator_reads_the_providers_and_the_team_spaces_each_serves()
    {
        var (status, providers) = await Get("/api/admin/ai-providers", Administrator);

        Assert.Equal(HttpStatusCode.OK, status);
        var openAi = Assert.Single(providers.GetProperty("providers").EnumerateArray());
        Assert.Equal(("openai", "llama3.1:8b", "http://localhost:11434/v1", false), (openAi.GetProperty("provider").GetString(), openAi.GetProperty("model").GetString(),
            openAi.GetProperty("endpoint").GetString(), openAi.GetProperty("everySpace").GetBoolean()));
        Assert.Equal(["openai-team"], openAi.GetProperty("spaces").EnumerateArray().Select(space => space.GetString()));
        Assert.True(openAi.TryGetProperty("credential", out _));
    }

    [Fact]
    public async Task The_administrator_reads_the_AI_calls_of_the_last_thirty_days()
    {
        await host.Services.GetRequiredService<IAiUsageJournalGateway>()
            .RecordAsync(new TeamSpaceId("openai-team"), new AiCalled(new AiProvider("openai"), "llama3.1:8b", "gap-filling", "POST /orders", new AiScore(1, 2)), TestContext.Current.CancellationToken);

        var (status, usage) = await Get("/api/admin/ai-usage", Administrator);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal((30, true), (usage.GetProperty("days").GetInt64(), usage.GetProperty("listed").GetBoolean()));
        Assert.Equal("""[{"provider":"openai","calls":1}]""", usage.GetProperty("providers").GetRawText());
        var call = Assert.Single(usage.GetProperty("latest").EnumerateArray());
        Assert.Equal(("openai-team", "gap-filling", "POST /orders", "0.50"), (call.GetProperty("teamSpace").GetString(), call.GetProperty("skill").GetString(),
            call.GetProperty("input").GetString(), call.GetProperty("score").GetString()));
        Assert.EndsWith("Z", call.GetProperty("at").GetString(), StringComparison.Ordinal);
        Assert.Equal("[]", usage.GetProperty("unreadable").GetRawText());
    }

    [Theory]
    [InlineData("/api/admin/ai-providers")]
    [InlineData("/api/admin/ai-usage")]
    public async Task Only_an_administrator_reads_the_administration_of_the_AI(string route)
    {
        var (status, refusal) = await Get(route, "openai-team");

        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public void An_AI_setting_that_cannot_be_used_stops_the_start_naming_it()
    {
        using var broken = new BrokenAiHost();

        var refused = Assert.ThrowsAny<Exception>(() => broken.CreateClient());

        Assert.Contains("foundry.ai.openai.timeout", Messages(refused), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_key_file_that_holds_no_key_stops_the_start_naming_it()
    {
        var keyFile = Path.Combine(Path.GetTempPath(), "foundry-key-" + Guid.NewGuid().ToString("N"));
        await File.WriteAllTextAsync(keyFile, "  \n", TestContext.Current.CancellationToken);
        try
        {
            using var blank = new BlankKeyHost(keyFile);

            var refused = Assert.ThrowsAny<Exception>(() => blank.CreateClient());

            Assert.Contains("foundry.ai.openai.key-path", Messages(refused), StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(keyFile);
        }
    }

    [Fact]
    public void A_host_that_misses_what_a_generation_needs_stops_at_the_start()
    {
        using var incomplete = new HostWithoutGapFillingLog();

        var refused = Assert.ThrowsAny<Exception>(() => incomplete.CreateClient());

        Assert.Contains(nameof(IGapFillingLog), Messages(refused), StringComparison.Ordinal);
    }

    private static string Messages(Exception? exception) => exception is null ? string.Empty : exception.Message + " | " + Messages(exception.InnerException);

    private async Task<(HttpStatusCode Status, JsonElement Body)> Get(string route, string groups)
    {
        using var client = host.CreateClient();
        return await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, route, groups));
    }

    /// <summary>The host with an OpenAI-compatible endpoint enabled for openai-team only, whose folder chose it.</summary>
    public sealed class AiHost : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.ai.openai.url"] = "http://localhost:11434/v1",
            ["foundry.ai.openai.model"] = "llama3.1:8b",
            ["foundry.ai.openai.spaces"] = "openai-team",
        };
    }

    /// <summary>A host whose composition forgot the log of the gaps the AI filled.</summary>
    private sealed class HostWithoutGapFillingLog : FoundryHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.RemoveAll<IGapFillingLog>());
        }
    }

    /// <summary>The same endpoint with a timeout that is no duration.</summary>
    private sealed class BrokenAiHost : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.ai.openai.url"] = "http://localhost:11434/v1",
            ["foundry.ai.openai.model"] = "llama3.1:8b",
            ["foundry.ai.openai.timeout"] = "soon",
        };
    }

    /// <summary>The same endpoint whose key file holds no key.</summary>
    private sealed class BlankKeyHost(string keyFile) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.ai.openai.url"] = "https://api.openai.com/v1",
            ["foundry.ai.openai.model"] = "gpt-4o-mini",
            ["foundry.ai.openai.key-path"] = keyFile,
        };
    }
}
