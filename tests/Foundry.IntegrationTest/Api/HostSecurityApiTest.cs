using System.Net;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What an instance's security settings change for a caller (PRD H12): the page that embeds the element calls from the
/// origins of <c>FOUNDRY_HOST_ORIGINS</c> only, listed with spaces and empty entries as an operator may write them, and
/// reads <c>Content-Disposition</c>; the administrators are the group <c>foundry.admin.group</c> names
/// and the people <c>foundry.admin.emails</c> names; a token is accepted
/// for the audience <c>FOUNDRY_OIDC_AUDIENCE</c> names.
/// </summary>
public sealed class HostSecurityApiTest(HostSecurityApiTest.SecuredHost host) : IClassFixture<HostSecurityApiTest.SecuredHost>
{
    private const string Portal = "https://portal.example.com";

    /// <summary>A signed-in person whose provider sends no group: an empty header would not be sent at all.</summary>
    private const string NoGroup = ",";

    [Fact]
    public async Task A_listed_origin_is_allowed_to_call_the_API_from_the_page()
    {
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/proposals/open");
        request.Headers.Add("Origin", Portal);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "foundry-team-space");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal([Portal], response.Headers.GetValues("Access-Control-Allow-Origin"));
        Assert.Contains("POST", string.Join(',', response.Headers.GetValues("Access-Control-Allow-Methods")), StringComparison.Ordinal);
        Assert.Contains("foundry-team-space", string.Join(',', response.Headers.GetValues("Access-Control-Allow-Headers")), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task The_page_of_a_listed_origin_reads_the_name_of_a_downloaded_file_the_version_of_a_setting_and_when_to_ask_again()
    {
        using var client = host.CreateClient();
        var request = Proposals.Request(HttpMethod.Get, "/api/proposals/open");
        request.Headers.Add("Origin", Portal);

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal([Portal], response.Headers.GetValues("Access-Control-Allow-Origin"));
        Assert.Equal(["Content-Disposition,ETag,RateLimit,RateLimit-Policy,Retry-After"], response.Headers.GetValues("Access-Control-Expose-Headers"));
    }

    [Fact]
    public async Task An_origin_not_listed_is_not_allowed()
    {
        using var client = host.CreateClient();
        var request = Proposals.Request(HttpMethod.Get, "/api/proposals/open");
        request.Headers.Add("Origin", "https://elsewhere.example.com");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task The_administrators_are_the_group_the_instance_names()
    {
        using var client = host.CreateClient();

        var (named, _) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, "/api/admin/ai-providers", "platform-admins"));
        var (standard, refusal) = await Proposals.SendAsync(client, Proposals.Request(HttpMethod.Get, "/api/admin/ai-providers", "foundry-admins"));

        Assert.Equal(HttpStatusCode.OK, named);
        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (standard, Proposals.Refusal(refusal)));
        Assert.False(string.IsNullOrWhiteSpace(refusal.GetProperty("detail").GetString()));
    }

    [Fact]
    public async Task A_person_the_instance_names_by_their_address_administers_it_without_any_group()
    {
        using var client = host.CreateClient();
        var named = Proposals.Request(HttpMethod.Get, "/api/admin/identity-provider", NoGroup);
        named.Headers.Add(TestIdentity.EmailHeader, "nadia@acme.example");
        var other = Proposals.Request(HttpMethod.Get, "/api/admin/identity-provider", NoGroup);
        other.Headers.Add(TestIdentity.EmailHeader, "claire@acme.example");

        var (read, provider) = await Proposals.SendAsync(client, named);
        var (refused, refusal) = await Proposals.SendAsync(client, other);

        Assert.Equal(HttpStatusCode.OK, read);
        Assert.Equal(0, provider.GetProperty("person").GetProperty("groups").GetArrayLength());
        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (refused, Proposals.Refusal(refusal)));
    }

    [Fact]
    public void An_administrator_named_by_no_address_stops_the_start()
    {
        using var misnamed = new MisnamedHost();

        var refusal = Record.Exception(misnamed.CreateClient);

        Assert.Contains("foundry.admin.emails names nadia,", Assert.IsType<ArgumentException>(refusal).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_token_is_accepted_for_the_audience_the_instance_names()
    {
        var bearer = host.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);

        Assert.Equal("foundry-portal", bearer.TokenValidationParameters.ValidAudience);
    }

    private sealed class MisnamedHost : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string> { ["FOUNDRY_ADMIN_EMAILS"] = "nadia" };
    }

    /// <summary>An Api host whose page is served from two origins, written with spaces and an empty entry, and whose administrators are platform-admins and Nadia, its tokens for foundry-portal.</summary>
    public sealed class SecuredHost : FoundryHost
    {
        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["FOUNDRY_HOST_ORIGINS"] = " " + Portal + " , ,https://other.example.com",
            ["foundry.admin.group"] = "platform-admins",
            ["FOUNDRY_ADMIN_EMAILS"] = "Nadia@acme.example",
            ["FOUNDRY_OIDC_AUDIENCE"] = "foundry-portal",
        };
    }
}
