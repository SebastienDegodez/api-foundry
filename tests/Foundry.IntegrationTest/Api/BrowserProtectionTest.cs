using System.Net;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What Foundry tells the browser with every answer (PRD-access A1.5): run no script but Foundry's own, and read a file as
/// the type it is served with, never as a script or a page it would guess.
/// </summary>
public sealed class BrowserProtectionTest(FoundryHost factory) : IClassFixture<FoundryHost>
{
    [Theory]
    [InlineData("/api/messages", HttpStatusCode.OK)]
    [InlineData("/q/health", HttpStatusCode.OK)]
    [InlineData("/api/proposals/unknown", HttpStatusCode.NotFound)]
    public async Task Every_answer_lets_the_browser_run_no_foreign_script_and_guess_no_type(string path, HttpStatusCode status)
    {
        using var client = factory.CreateClient();

        using var answer = await client.SendAsync(Proposals.Request(HttpMethod.Get, path), TestContext.Current.CancellationToken);

        Assert.Equal(status, answer.StatusCode);
        Assert.Equal([await PolicyOfTheJourneysAsync()], answer.Headers.GetValues("Content-Security-Policy"));
        Assert.Equal(["nosniff"], answer.Headers.GetValues("X-Content-Type-Options"));
    }

    /// <summary>The policy the Playwright journeys of the web page run under.</summary>
    internal static async Task<string> PolicyOfTheJourneysAsync()
    {
        var file = Path.Combine(AppContext.BaseDirectory, "Simulations", "reference", "web-page", "content-security-policy.txt");
        return (await File.ReadAllTextAsync(file, TestContext.Current.CancellationToken)).TrimEnd();
    }
}
