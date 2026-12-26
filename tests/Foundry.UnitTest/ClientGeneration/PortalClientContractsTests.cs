using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Application.ClientGeneration;
using Foundry.Application.ContractAudits;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.Infrastructure.FoundryInstances;
using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.ClientGeneration;

/// <summary>
/// Which of the two contracts of an instance the command line asks for (EP-006-S10): the one of the platform, then, when it refuses
/// the person, the one open to their partner company; against a loopback instance that answers these addresses alone.
/// </summary>
public sealed class PortalClientContractsTests : IDisposable
{
    private const string Platform = "/api/portal/apis/acme-payments/client-contract";
    private const string Partner = "/api/partner/apis/acme-payments/client-contract";
    private const string Contract = """{"name":"acme-payments","version":"2.3.0","content":"openapi: 3.0.3\npaths:\n  /payments:\n    get:\n      operationId: payments.list\n"}""";

    private static readonly ApiName Payments = new("acme-payments");

    private readonly Dictionary<string, (int Status, string Body)> answers = [];
    private readonly List<string> asked = [];
    private readonly HttpListener listener = new();
    private readonly FoundryInstance foundry;

    public PortalClientContractsTests()
    {
        using (var free = new TcpListener(IPAddress.Loopback, 0))
        {
            free.Start();
            listener.Prefixes.Add($"http://127.0.0.1:{((IPEndPoint)free.LocalEndpoint).Port}/");
        }

        listener.Start();
        foundry = FoundryInstance.At(listener.Prefixes.Single(), "tok", null, "fr", new CommandFiles(Path.GetTempPath()));
        _ = AnswerAsync();
    }

    public void Dispose()
    {
        foundry.Dispose();
        listener.Close();
    }

    [Fact]
    public async Task The_contract_of_the_platform_is_enough_for_a_person_it_serves()
    {
        answers[Platform] = (200, Contract);

        var served = await ServedAsync(null);

        Assert.Equal(ApiIdentity.Of("acme-payments", "2.3.0"), served!.Api);
        Assert.Equal([Platform], asked);
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("2.3.0", "?version=2.3.0")]
    public async Task A_person_the_platform_refuses_is_served_the_contract_open_to_their_company(string? version, string query)
    {
        answers[Platform] = (403, string.Empty);
        answers[Partner] = (200, Contract);

        var served = await ServedAsync(version);

        Assert.Contains("payments.list", served!.Content, StringComparison.Ordinal);
        Assert.Equal([Platform + query, Partner + query], asked);
    }

    [Fact]
    public async Task A_person_the_platform_tells_why_it_refuses_is_told_it_and_nothing_more_is_asked()
    {
        answers[Platform] = (403, """{"reason":"NotATeamSpaceMember","detail":"you belong to no team space"}""");
        answers[Partner] = (200, Contract);

        var refused = await Assert.ThrowsAsync<FoundryRefusedException>(() => ServedAsync(null));

        Assert.Equal("NotATeamSpaceMember", refused.Reason);
        Assert.Equal([Platform], asked);
    }

    [Theory]
    [InlineData(403, "NotAPartner")]
    [InlineData(404, "ApiNotInCatalogue")]
    [InlineData(404, "PartnerContractUnavailable")]
    [InlineData(503, "PartnerContractNotReady")]
    public async Task What_the_partner_portal_refuses_is_told_as_it_is(int status, string reason)
    {
        answers[Platform] = (403, string.Empty);
        answers[Partner] = (status, $$"""{"reason":"{{reason}}","detail":"no"}""");

        var refused = await Assert.ThrowsAsync<FoundryRefusedException>(() => ServedAsync("2.3.0"));

        Assert.Equal((status, reason), (refused.Status, refused.Reason));
    }

    [Fact]
    public async Task A_version_the_company_does_not_read_is_none_and_any_other_refusal_of_the_platform_asks_nothing_more()
    {
        answers[Platform] = (403, string.Empty);
        answers[Partner] = (404, """{"reason":"ContractVersionNotServed","detail":"no"}""");
        Assert.Null(await ServedAsync("2.2.0"));
        asked.Clear();
        answers[Platform] = (404, """{"reason":"ApiNotInCatalogue","detail":"no"}""");

        await Assert.ThrowsAsync<FoundryRefusedException>(() => ServedAsync(null));

        Assert.Equal([Platform], asked);
    }

    private Task<ServedClientContract?> ServedAsync(string? version) =>
        new PortalClientContracts(foundry, new ContractOperationsDescriptions(new YamlContractDescriptions()))
            .ServedAsync(Payments, version is null ? null : new ApiVersion(version), TestContext.Current.CancellationToken);

    private async Task AnswerAsync()
    {
        while (listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await listener.GetContextAsync();
            }
            catch (Exception closed) when (closed is HttpListenerException or ObjectDisposedException)
            {
                return;
            }

            asked.Add(context.Request.Url!.PathAndQuery);
            var (status, body) = answers.GetValueOrDefault(context.Request.Url.AbsolutePath, (500, string.Empty));
            context.Response.StatusCode = status;
            context.Response.Close(Encoding.UTF8.GetBytes(body), willBlock: false);
        }
    }
}
