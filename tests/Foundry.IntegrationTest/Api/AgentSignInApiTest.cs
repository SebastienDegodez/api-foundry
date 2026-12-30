using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// Where « Connecter un agent » sends the browser (PRD-access, A6.5), <c>GET /api/my-agents/sign-in</c>: to the identity provider for API Foundry MCP
/// alone, whatever other client the address of the page names.
/// </summary>
public sealed class AgentSignInApiTest
{
    private const string Rest = "&redirect_uri=https%3A%2F%2Fmcp%2Fback&response_type=code&state=7f";

    [Fact]
    public async Task The_browser_goes_on_to_the_provider_for_the_client_of_API_Foundry_MCP()
    {
        var (status, answer) = await AskAsync("foundry-mcp", "client_id=foundry-mcp" + Rest);

        Assert.Equal(HttpStatusCode.OK, status);
        var address = answer.GetProperty("address").GetString();
        Assert.StartsWith("https://sso.acme.example/authorize?", address, StringComparison.Ordinal);
        Assert.Contains("client_id=foundry-mcp&", address, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("foundry-mcp", "another-client")]
    [InlineData("foundry-mcp", "Foundry-MCP")]
    [InlineData(null, "foundry-mcp")]
    public async Task The_browser_goes_nowhere_for_another_client_nor_without_the_setting_that_names_it(string? setting, string client)
    {
        var (status, refusal) = await AskAsync(setting, "client_id=" + client + Rest);

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (status, Proposals.Refusal(refusal)));
        Assert.Equal("request", refusal.GetProperty("parameters")[0].GetString());
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> AskAsync(string? setting, string request)
    {
        using var host = new ProviderHost(setting);
        using var client = host.CreateClient();
        using var asked = Proposals.Request(HttpMethod.Get, "/api/my-agents/sign-in?request=" + Uri.EscapeDataString(request));
        return await Proposals.SendAsync(client, asked);
    }

    /// <summary>A host whose identity provider is known, and whose setting names the client of API Foundry MCP, or none.</summary>
    private sealed class ProviderHost(string? client) : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings =>
            client is null ? new Dictionary<string, string>() : new Dictionary<string, string> { ["foundry.mcp.person-client"] = client };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(
                    new OpenIdConnectConfiguration { AuthorizationEndpoint = "https://sso.acme.example/authorize" })));
        }
    }
}
