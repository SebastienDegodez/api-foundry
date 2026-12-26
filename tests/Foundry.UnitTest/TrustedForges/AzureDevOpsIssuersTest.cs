using System.Net;
using Foundry.Application.Access;
using Foundry.Domain.Access;
using Foundry.Infrastructure.AzureDevOps;
using Foundry.Infrastructure.Forges;
using Microsoft.Extensions.Configuration;

namespace Foundry.UnitTest.TrustedForges;

/// <summary>
/// The issuers of the pipelines of Azure DevOps (EP-007), a platform played in memory: Foundry builds the address from the identifier, accepts an issuer
/// that names itself and publishes a key, and tells an organisation nobody knows from a network that does not answer.
/// </summary>
public sealed class AzureDevOpsIssuersTest : IDisposable
{
    private const string Platform = "https://vstoken.dev.azure.com";
    private const string Issuer = Platform + "/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913";
    private const string Discovery = Issuer + "/.well-known/openid-configuration";
    private const string Keys = Issuer + "/.well-known/jwks";
    private const string OneKey = """{"keys":[{"kty":"RSA","use":"sig","n":"AQAB","e":"AQAB"}]}""";

    private static readonly ForgeOrganisationId Contoso = ForgeOrganisationId.Read("7F3C1A52-0B8E-4D7A-9C55-2E61D0A4B913")!;

    private readonly Played played = new();
    private readonly Told told = new();

    public void Dispose() => played.Dispose();

    [Theory]
    [InlineData(OneKey)]
    [InlineData("""{"keys":[{"kty":"EC","use":"sig"},{"kty":"RSA","n":"AQAB","e":"AQAB"}]}""")]
    public async Task An_issuer_that_names_itself_and_publishes_a_key_is_accepted_at_the_address_built_from_the_identifier(string keys)
    {
        played.Answers[Discovery] = () => Json(Described(Issuer, Keys));
        played.Answers[Keys] = () => Json(keys);
        using var issuers = Issuers();

        await issuers.RequireAsync(Contoso, Stop);

        Assert.Equal(Issuer, issuers.AddressOf(Contoso));
        Assert.Equal([Discovery, Keys], played.Asked);
        Assert.Empty(told.Warnings);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Gone)]
    public async Task An_issuer_that_is_not_there_is_an_organisation_not_found(HttpStatusCode status)
    {
        played.Answers[Discovery] = () => new HttpResponseMessage(status);
        using var issuers = Issuers();

        await Assert.ThrowsAsync<ForgeOrganisationNotFoundException>(() => issuers.RequireAsync(Contoso, Stop));
        Assert.Empty(told.Warnings);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.ProxyAuthenticationRequired)]
    [InlineData(HttpStatusCode.RequestTimeout)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task A_failure_or_a_proxy_that_refuses_the_way_says_nothing_of_the_organisation(HttpStatusCode status)
    {
        played.Answers[Discovery] = () => new HttpResponseMessage(status);
        using var issuers = Issuers();

        await Assert.ThrowsAsync<ForgeIssuerUnreachableException>(() => issuers.RequireAsync(Contoso, Stop));
        Assert.Equal($"the issuer of the pipelines of Azure DevOps at {Discovery} gave no answer: it answered {(int)status}", Assert.Single(told.Warnings));
    }

    [Fact]
    public async Task A_network_that_does_not_answer_is_no_unknown_organisation()
    {
        played.Answers[Discovery] = () => throw new HttpRequestException("no such host");
        using var issuers = Issuers();

        await Assert.ThrowsAsync<ForgeIssuerUnreachableException>(() => issuers.RequireAsync(Contoso, Stop));
        Assert.Contains("no such host", Assert.Single(told.Warnings), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_issuer_that_keeps_Foundry_waiting_is_given_up()
    {
        played.Silent = true;
        using var issuers = new AzureDevOpsIssuers(Platform, told, played, TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAsync<ForgeIssuerUnreachableException>(() => issuers.RequireAsync(Contoso, Stop));
    }

    // The instance stops: nothing is said of the issuer.
    [Fact]
    public async Task A_call_given_up_by_its_caller_is_no_unreachable_issuer()
    {
        played.Silent = true;
        using var issuers = Issuers();
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(Stop);
        stop.CancelAfter(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => issuers.RequireAsync(Contoso, stop.Token));
        Assert.Empty(told.Warnings);
    }

    // The channel of the product itself, whose platform is no address of the public network: nothing is asked of it.
    [Fact]
    public async Task Foundry_only_reaches_the_issuers_on_the_public_network()
    {
        using var issuers = new AzureDevOpsIssuers("https://127.0.0.1:1", told);

        await Assert.ThrowsAsync<ForgeIssuerUnreachableException>(() => issuers.RequireAsync(Contoso, Stop));
        Assert.Contains("127.0.0.1 is no address of the public network", Assert.Single(told.Warnings), StringComparison.Ordinal);
    }

    [Fact]
    public async Task What_an_issuer_writes_never_forges_a_line_of_the_log()
    {
        played.Answers[Discovery] = () => Json(Described(Issuer, Keys + "?a\\nb"));
        played.Failure = new HttpRequestException("cut\nshort");
        using var issuers = Issuers();

        await Assert.ThrowsAsync<ForgeIssuerUnreachableException>(() => issuers.RequireAsync(Contoso, Stop));
        Assert.Equal($"the issuer of the pipelines of Azure DevOps at {Keys}?a\\u000ab gave no answer: cut\\u000ashort", Assert.Single(told.Warnings));
    }

    // Another organisation, its own address closed by a slash, no issuer, no keys, keys on a plain channel, at no address or on a private network, a
    // text or a name that is no Unicode, then no description at all.
    [Theory]
    [InlineData("""{"issuer":"https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b914","jwks_uri":"https://vstoken.dev.azure.com/keys"}""")]
    [InlineData("""{"issuer":"https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913/","jwks_uri":"https://vstoken.dev.azure.com/keys"}""")]
    [InlineData("""{"jwks_uri":"https://vstoken.dev.azure.com/keys"}""")]
    [InlineData("""{"issuer":"https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913"}""")]
    [InlineData("""{"issuer":"https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913","jwks_uri":"http://vstoken.dev.azure.com/keys"}""")]
    [InlineData("""{"issuer":"https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913","jwks_uri":"keys"}""")]
    [InlineData("""{"issuer":"https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913","jwks_uri":"http://127.0.0.1/keys"}""")]
    [InlineData("""{"issuer":"https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913","jwks_uri":"https://169.254.169.254/keys"}""")]
    [InlineData("""{"issuer":"https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913","jwks_uri":"https://[::1]/keys"}""")]
    [InlineData("""{"issuer":"\ud800"}""")]
    [InlineData("""{"\ud800":"","issuer":"https://vstoken.dev.azure.com/7f3c1a52-0b8e-4d7a-9c55-2e61d0a4b913"}""")]
    [InlineData("[]")]
    [InlineData("<html>Sign in</html>")]
    public async Task What_describes_no_issuer_of_this_organisation_is_refused_without_reading_any_key(string document)
    {
        played.Answers[Discovery] = () => Json(document);
        using var issuers = Issuers();

        await Assert.ThrowsAsync<ForgeIssuerMismatchException>(() => issuers.RequireAsync(Contoso, Stop));
        Assert.Equal([Discovery], played.Asked);
    }

    [Fact]
    public async Task An_answer_longer_than_Foundry_reads_is_refused()
    {
        played.Answers[Discovery] = () => Json(Described(Issuer, Keys) + new string(' ', (int)AzureDevOpsIssuers.LargestAnswer));
        using var issuers = Issuers();

        await Assert.ThrowsAsync<ForgeIssuerMismatchException>(() => issuers.RequireAsync(Contoso, Stop));
        Assert.Empty(told.Warnings);
    }

    [Theory]
    [InlineData(HttpStatusCode.Found)]
    [InlineData(HttpStatusCode.PermanentRedirect)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.NoContent)]
    public async Task A_redirection_and_any_other_answer_is_not_what_an_issuer_answers(HttpStatusCode status)
    {
        played.Answers[Discovery] = () => new HttpResponseMessage(status) { Headers = { Location = new Uri("https://login.example/") } };
        using var issuers = Issuers();

        await Assert.ThrowsAsync<ForgeIssuerMismatchException>(() => issuers.RequireAsync(Contoso, Stop));
        Assert.Equal([Discovery], played.Asked);
    }

    [Theory]
    [InlineData("""{"keys":[]}""")]
    [InlineData("""{"keys":"none"}""")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("""{"keys":[{"kty":"EC","use":"sig"}]}""")]
    [InlineData("""{"keys":[{"kty":"RSA","use":"enc","n":"AQAB","e":"AQAB"}]}""")]
    [InlineData("""{"keys":[{"kty":"RSA","use":"sig","e":"AQAB"}]}""")]
    [InlineData("""{"keys":[{"kty":"RSA","use":"sig","n":"AQAB"}]}""")]
    [InlineData("""{"keys":[{"kty":"RSA","use":"sig","n":"","e":"AQAB"}]}""")]
    [InlineData("""{"keys":[{"kty":"RSA","use":"\ud800","n":"AQAB","e":"AQAB"}]}""")]
    public async Task An_issuer_without_a_key_that_signs_is_refused(string keys)
    {
        played.Answers[Discovery] = () => Json(Described(Issuer, Keys));
        played.Answers[Keys] = () => Json(keys);
        using var issuers = Issuers();

        await Assert.ThrowsAsync<ForgeIssuerMismatchException>(() => issuers.RequireAsync(Contoso, Stop));
    }

    // The organisation is known: its keys missing is not « organisation introuvable ».
    [Fact]
    public async Task Keys_that_are_not_where_the_issuer_says_are_a_mismatch()
    {
        played.Answers[Discovery] = () => Json(Described(Issuer, Keys));
        played.Answers[Keys] = () => new HttpResponseMessage(HttpStatusCode.NotFound);
        using var issuers = Issuers();

        await Assert.ThrowsAsync<ForgeIssuerMismatchException>(() => issuers.RequireAsync(Contoso, Stop));
    }

    [Theory]
    [InlineData(null, "https://vstoken.dev.azure.com")]
    [InlineData("", "https://vstoken.dev.azure.com")]
    [InlineData(" https://ado.acme.example/issuers/ ", "https://ado.acme.example/issuers")]
    [InlineData("http://127.0.0.1:8080", "http://127.0.0.1:8080")]
    public void The_issuers_begin_with_the_setting_or_the_address_of_Azure_DevOps(string? written, string platform) =>
        Assert.Equal(platform, AzureDevOpsIssuers.PlatformOf(Settings(written)));

    [Theory]
    [InlineData("http://ado.acme.example")]
    [InlineData("vstoken.dev.azure.com")]
    [InlineData("https://vstoken.dev.azure.com/?tenant=acme")]
    [InlineData("https://vstoken.dev.azure.com/#acme")]
    [InlineData("https://foundry:secret@vstoken.dev.azure.com")]
    public void A_setting_that_is_no_https_address_is_refused_naming_it(string written)
    {
        var refused = Assert.Throws<ArgumentException>(() => AzureDevOpsIssuers.PlatformOf(Settings(written)));

        Assert.StartsWith("foundry.azure-devops.pipelines-issuer must be an https address without a query: the issuers of the pipelines of Azure DevOps begin with it", refused.Message, StringComparison.Ordinal);
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static IConfiguration Settings(string? written) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["foundry:azure-devops:pipelines-issuer"] = written }).Build();

    private static string Described(string issuer, string keys) => $$"""{"issuer":"{{issuer}}","jwks_uri":"{{keys}}"}""";

    private static HttpResponseMessage Json(string text) => new(HttpStatusCode.OK) { Content = new StringContent(text) };

    private AzureDevOpsIssuers Issuers() => new(Platform, told, played, TimeSpan.FromSeconds(30));

    /// <summary>Azure DevOps, address by address.</summary>
    private sealed class Played : HttpMessageHandler
    {
        public Dictionary<string, Func<HttpResponseMessage>> Answers { get; } = [];

        public List<string> Asked { get; } = [];

        public bool Silent { get; set; }

        /// <summary>What stops whoever asks for an address that has no answer.</summary>
        public Exception? Failure { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked.Add(request.RequestUri!.AbsoluteUri);
            if (Silent)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return Answers.TryGetValue(request.RequestUri.AbsoluteUri, out var answer) ? answer() : throw Failure ?? new KeyNotFoundException(request.RequestUri.AbsoluteUri);
        }
    }

    private sealed class Told : IForgeLog
    {
        public List<string> Warnings { get; } = [];

        public void Info(string message) => Warnings.Add(message);

        public void Warn(string message) => Warnings.Add(message);
    }
}
