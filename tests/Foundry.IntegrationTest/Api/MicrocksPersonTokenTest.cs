using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using Foundry.Api.Security;
using Foundry.Application.Design.Published;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features.Authentication;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The token a person reads Microcks with, as the identity provider answers (PRD-access A1.5): <c>null</c>, which lets the service account read,
/// only for whoever has no such token to ask for. Whatever goes wrong for the others is a failure (Q1, Q3).
/// </summary>
public sealed class MicrocksPersonTokenTest : IDisposable
{
    private const string Given = """{"access_token":"claire-for-microcks","expires_in":300}""";

    private readonly Provider provider = new();
    private readonly HttpClient channel;
    private readonly BrowserSessionTickets tickets =
        new(new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())), new EphemeralDataProtectionProvider(), TimeProvider.System);

    public MicrocksPersonTokenTest() => channel = new HttpClient(provider);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task One_exchange_serves_every_read_of_the_session()
    {
        provider.Answers(HttpStatusCode.OK, Given);
        var first = await RequestAsync();

        var read = await Task.WhenAll(TokenOfAsync(first), TokenOfAsync(first));
        var later = await TokenOfAsync(WithSession(SessionIn(first)));

        Assert.Equal(["claire-for-microcks", "claire-for-microcks", "claire-for-microcks"], [.. read, later]);
        Assert.Equal(1, provider.Asked);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "{}", MicrocksAccessRefusedException.Reason)]
    [InlineData(HttpStatusCode.OK, "{}", MicrocksUnavailableException.Reason)]
    [InlineData(HttpStatusCode.OK, """{"access_token":"","expires_in":300}""", MicrocksUnavailableException.Reason)]
    [InlineData(HttpStatusCode.OK, "<html>maintenance</html>", MicrocksUnavailableException.Reason)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "", MicrocksUnavailableException.Reason)]
    public async Task A_provider_that_gives_no_token_never_leaves_the_read_to_the_service_account(HttpStatusCode status, string body, string reason)
    {
        provider.Answers(status, body);

        Assert.Equal(reason, (await Assert.ThrowsAnyAsync<Exception>(async () => await TokenOfAsync(await RequestAsync()))).Message);
    }

    [Fact]
    public async Task A_session_without_the_token_of_its_person_is_refused() =>
        await Assert.ThrowsAsync<MicrocksAccessRefusedException>(async () => await TokenOfAsync(await RequestAsync(accessToken: null)));

    [Fact]
    public async Task Nothing_is_asked_for_a_partner_company_a_request_without_session_or_no_request()
    {
        var partner = await RequestAsync();
        SessionIn(partner).Items[".foundry.partner"] = "lumen-bank";

        Assert.Equal([null, null, null], new[] { await TokenOfAsync(partner), await TokenOfAsync(new DefaultHttpContext()), await TokenOfAsync(null) });
        Assert.Equal(0, provider.Asked);
    }

    public void Dispose() => channel.Dispose();

    private Task<string?> TokenOfAsync(HttpContext? request)
    {
        var options = new OpenIdConnectOptions
        {
            Backchannel = channel,
            ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(new() { Issuer = "https://sso.example", TokenEndpoint = "https://sso.example/token" }),
        };
        using var key = RSA.Create(2048);
        return new MicrocksPersonToken(new MicrocksPersonSettings("microcks-app", HasItsOwnRealm: false), new BrowserSessionSettings("foundry-bff", ClientKey.Of(key)),
            new Same(options), tickets, new ConfigurationBuilder().Build(), NullLogger<MicrocksPersonToken>.Instance).OfAsync(request, Cancellation);
    }

    private async Task<HttpContext> RequestAsync(string? accessToken = "claire-for-foundry")
    {
        var session = new AuthenticationProperties();
        session.StoreTokens(accessToken is null ? [] : [new AuthenticationToken { Name = "access_token", Value = accessToken }]);
        var key = await tickets.StoreAsync(new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity("test")), session, BrowserSession.CookieScheme));
        return WithSession((await tickets.RetrieveAsync(key))!.Properties);
    }

    private static DefaultHttpContext WithSession(AuthenticationProperties session)
    {
        var request = new DefaultHttpContext();
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity("test")), session, BrowserSession.CookieScheme);
        request.Features.Set<IAuthenticateResultFeature>(new SignedIn { AuthenticateResult = AuthenticateResult.Success(ticket) });
        return request;
    }

    private static AuthenticationProperties SessionIn(HttpContext request) => request.Features.Get<IAuthenticateResultFeature>()!.AuthenticateResult!.Properties!;

    private sealed class SignedIn : IAuthenticateResultFeature
    {
        public AuthenticateResult? AuthenticateResult { get; set; }
    }

    private sealed class Same(OpenIdConnectOptions options) : IOptionsMonitor<OpenIdConnectOptions>
    {
        public OpenIdConnectOptions CurrentValue => options;

        public OpenIdConnectOptions Get(string? name) => options;

        public IDisposable? OnChange(Action<OpenIdConnectOptions, string?> listener) => null;
    }

    private sealed class Provider : HttpMessageHandler
    {
        private HttpStatusCode status;
        private string body = string.Empty;
        private int asked;

        public int Asked => asked;

        public void Answers(HttpStatusCode code, string text) => (status, body) = (code, text);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref asked);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }
}
