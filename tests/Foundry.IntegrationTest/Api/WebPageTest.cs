using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The stand-alone web page served by Foundry itself (PRD-access A1.5), from the folder <c>FOUNDRY_WEBUI_DIRECTORY</c>
/// names: its files need no sign-in, the API still does, and no other path falls back to the page.
/// </summary>
public sealed class WebPageTest
{
    [Fact]
    public async Task The_page_its_files_and_its_labels_are_served_without_sign_in_while_the_api_still_asks_for_one()
    {
        using var host = new WebPageHost(BuiltPage());
        using var browser = host.CreateClient();

        using var page = await browser.GetAsync("/", TestContext.Current.CancellationToken);
        using var script = await browser.GetAsync("/assets/shell.js", TestContext.Current.CancellationToken);
        using var labels = await browser.GetAsync("/api/messages", TestContext.Current.CancellationToken);
        using var api = await browser.GetAsync("/api/portal/catalogue", TestContext.Current.CancellationToken);
        using var unknown = await browser.GetAsync("/catalogue", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal("text/html", page.Content.Headers.ContentType?.MediaType);
        Assert.Contains("<microcks-foundry>", await page.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
        Assert.Equal((HttpStatusCode.OK, "text/javascript"), (script.StatusCode, script.Content.Headers.ContentType?.MediaType));
        Assert.Equal(HttpStatusCode.OK, labels.StatusCode);
        Assert.Equal((HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized), (api.StatusCode, unknown.StatusCode));
    }

    [Fact]
    public async Task The_page_and_its_scripts_let_the_browser_run_no_foreign_script_and_guess_no_type()
    {
        using var host = new WebPageHost(BuiltPage());
        using var browser = host.CreateClient();
        var policy = await BrowserProtectionTest.PolicyOfTheJourneysAsync();

        using var page = await browser.GetAsync("/", TestContext.Current.CancellationToken);
        using var script = await browser.GetAsync("/assets/shell.js", TestContext.Current.CancellationToken);

        Assert.All([page, script], answer =>
        {
            Assert.Equal([policy], answer.Headers.GetValues("Content-Security-Policy"));
            Assert.Equal(["nosniff"], answer.Headers.GetValues("X-Content-Type-Options"));
        });
    }

    [Fact]
    public async Task The_address_api_foundry_mcp_sends_a_person_to_opens_the_page_that_connects_an_agent_with_the_whole_request()
    {
        using var host = new WebPageHost(BuiltPage());
        using var browser = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var sent = await browser.GetAsync(
            "/connect-agent?client_id=foundry-mcp&redirect_uri=https%3A%2F%2Fmcp%2Fback&response_type=code&state=7f", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Redirect, sent.StatusCode);
        Assert.Equal(
            "/?client_id=foundry-mcp&redirect_uri=https%3A%2F%2Fmcp%2Fback&response_type=code&state=7f#connect-agent", sent.Headers.Location?.OriginalString);
    }

    [Fact]
    public void A_folder_that_holds_no_built_page_stops_the_start_naming_the_setting()
    {
        using var host = new WebPageHost(Directory.CreateTempSubdirectory("foundry-no-page-").FullName);

        var refused = Assert.Throws<ArgumentException>(() => host.CreateClient());

        Assert.StartsWith("FOUNDRY_WEBUI_DIRECTORY", refused.Message, StringComparison.Ordinal);
    }

    /// <summary>A built page in a folder of its own: its index and one script.</summary>
    private static string BuiltPage()
    {
        var folder = Directory.CreateTempSubdirectory("foundry-page-");
        File.WriteAllText(Path.Combine(folder.FullName, "index.html"), "<!doctype html><title>API Foundry</title><microcks-foundry></microcks-foundry>");
        Directory.CreateDirectory(Path.Combine(folder.FullName, "assets"));
        File.WriteAllText(Path.Combine(folder.FullName, "assets", "shell.js"), "console.log('shell');");
        return folder.FullName;
    }

    /// <summary>The host with the page's folder set, OIDC off: every API call answers 401.</summary>
    private sealed class WebPageHost(string directory) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.WitnessTheContract();
            builder.UseSetting("foundry:otlp:http:port", "0");
            builder.UseSetting("foundry:otlp:grpc:port", "0");
            builder.UseSetting("foundry:traffic:tokens-path", Path.Combine(AppContext.BaseDirectory, "Simulations", "traffic", "tokens.properties"));
            builder.UseSetting("foundry:team-spaces:directory", Path.Combine(AppContext.BaseDirectory, "Simulations", "team-spaces"));
            builder.UseSetting("FOUNDRY_WEBUI_DIRECTORY", directory);
        }
    }
}
