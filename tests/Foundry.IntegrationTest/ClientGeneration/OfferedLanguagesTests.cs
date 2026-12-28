using System.Net.Http.Json;
using System.Text.Json;
using Foundry.IntegrationTest.Api;
using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The languages an instance offers its typed clients in (FR-410), <c>FOUNDRY_CLIENTS_LANGUAGES</c>: both portals show them, the
/// command line connected to the instance obeys them before it reads a contract or writes a file, and a list that cannot be
/// used stops the start.
/// </summary>
public sealed class OfferedLanguagesTests : IDisposable
{
    private readonly DirectoryInfo repository = Directory.CreateTempSubdirectory("checkout-service-");

    public void Dispose() => repository.Delete(recursive: true);

    [Theory]
    [InlineData("api/portal/client-generator")]
    [InlineData("api/partner/client-generator")]
    public async Task Each_portal_shows_the_languages_of_the_instance_in_their_order(string portal)
    {
        using var host = new LanguagesHost("typescript, csharp");
        using var client = host.CreateClient();
        if (portal.StartsWith("api/partner/", StringComparison.Ordinal))
        {
            client.DefaultRequestHeaders.Add(TestIdentity.IssuerHeader, LanguagesHost.LumenBank);
        }

        var generator = await client.GetFromJsonAsync<JsonElement>(portal, TestContext.Current.CancellationToken);

        Assert.Equal(["typescript", "csharp"], generator.GetProperty("languages").EnumerateArray().Select(language => language.GetProperty("language").GetString()));
    }

    [Fact]
    public async Task The_command_line_refuses_a_language_the_instance_does_not_offer_and_writes_nothing()
    {
        using var host = new LanguagesHost("csharp, typescript");
        host.UseKestrel(0);
        host.StartServer();

        var run = await CliRun.In(repository.FullName, new Dictionary<string, string> { ["LANG"] = "fr_FR.UTF-8", ["FOUNDRY_URL"] = host.ClientOptions.BaseAddress.ToString() },
            "client", "generate", "acme-payments", "--lang", "php");

        Assert.Equal((64, "php n'est pas proposé ici. Langages proposés : csharp, typescript\n"), (run.ExitCode, run.Errors));
        Assert.Empty(repository.EnumerateFileSystemInfos());
    }

    [Theory]
    [InlineData("csharp, cobol", "cobol")]
    [InlineData("", "names no language")]
    public void A_list_that_cannot_be_used_stops_the_start_naming_the_possible_languages(string languages, string wrong)
    {
        using var host = new LanguagesHost(languages);

        var refused = Assert.ThrowsAny<Exception>(() => host.CreateClient()).ToString();

        Assert.All(["foundry.clients.languages", wrong, "csharp, java, python, typescript, go, php, ruby, dart"], named => Assert.Contains(named, refused, StringComparison.Ordinal));
    }

    /// <summary>The host of an instance whose administrator gave this list.</summary>
    private sealed class LanguagesHost(string languages) : FoundryHost
    {
        /// <summary>The issuer of the people of a partner company.</summary>
        internal const string LumenBank = "https://login.lumen-bank.example";

        protected override string? Groups => "checkout-team";

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.clients.languages"] = languages,
            ["foundry.catalogue.projection-interval"] = "PT0S",
            ["foundry.partners"] = "lumen-bank",
            ["foundry.partner.lumen-bank.name"] = "Lumen Bank",
            ["foundry.partner.lumen-bank.issuer"] = LumenBank,
        };
    }
}
