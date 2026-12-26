using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Foundry.Application.Access;
using Foundry.Application.Catalogue;
using Foundry.Domain.Access;
using Foundry.Domain.Catalogue;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ClientGeneration;
using Foundry.IntegrationTest.Forges;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// One replica of an instance on a GitHub Enterprise Server the test holds (<see cref="EnterpriseServer"/>): acme-payments and acme-ledger of payments-team,
/// order-api of checkout-team, the repositories of each bound to it, and the text of the contracts, which Microcks would serve.
/// </summary>
internal sealed class TrustedPipelinesHost(EnterpriseServer forge, IReadOnlyDictionary<string, string> storage, FakeTimeProvider clock, string publicUrl = SdkContractHost.Foundry) : FoundryHost
{
    public const string Docs = "payments-team/acme-payments-docs";
    public const long DocsId = 812801;

    private static readonly DateTimeOffset Decided = new(2027, 1, 2, 9, 0, 0, TimeSpan.Zero);

    protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>(storage)
    {
        ["foundry.github-app.id"] = GitHubSimulation.AppId,
        ["foundry.github-app.private-key-path"] = GitHubAppKeys.Pkcs1File(),
        ["foundry.github.url"] = forge.Api,
        ["foundry.github.timeout"] = "5s",
        ["foundry.public-url"] = publicUrl,
        ["foundry.microcks.url"] = "http://microcks.acme.example:8080",
        ["foundry.github.team-bindings"] = "payments-team=payments-team/*,checkout-team=checkout-team/*",
        ["foundry.catalogue.projection-interval"] = "PT0S",
    };

    /// <summary>What the instance holds: its catalogue, Inès administrator of payments-team, and the SDK repository of acme-payments Thomas gave.</summary>
    public async Task<TrustedPipelinesHost> SeededAsync()
    {
        await Services.GetRequiredService<ICatalogueStoreGateway>().WriteAsync(InternalCatalogue.Of(
            [Owned("acme-payments", "payments-team"), Owned("acme-ledger", "payments-team"), Owned("Order API", "payments-team"), Owned("order-api", "checkout-team")], clock.GetUtcNow()), Stop);
        await Services.GetRequiredService<IRoleJournalGateway>().RecordAsync(new TeamSpaceId("payments-team"), new RoleDecisionId(Guid.NewGuid()),
            new RoleDecision(new RoleChange(PersonEmail.Named("ines@acme.example")!, new RoleReplacement(null, SpaceRole.Administrator)), new RoleTrace("Thomas", Decided)), Stop);
        await Services.GetRequiredService<Application.ClientGeneration.ISdkRepositoryWriterGateway>().RecordAsync(new SdkRepositoryId(Guid.NewGuid()),
            new SdkRepository(new SdkTarget(new ApiName("acme-payments"), ClientLanguage.CSharp), new RepositoryName(Domain.SharedKernel.Forge.GitHub, EnterpriseServer.SdkRepository))
                .GivenBy(new SdkGift("Thomas", Decided)), Stop);
        return this;
    }

    /// <summary>What this person asks signed in to the page, in French.</summary>
    public async Task<(HttpStatusCode Status, JsonElement Body)> AsAsync(string person, HttpMethod method, string route, object? body = null, Action<HttpRequestMessage>? prepare = null)
    {
        var groups = person switch
        {
            "thomas" => "foundry-admins",
            "olga" => "checkout-team",
            _ => "payments-team",
        };
        using var request = Proposals.Request(method, route, groups, body);
        request.Headers.Remove("Accept-Language");
        request.Headers.Add("Accept-Language", "fr");
        request.Headers.Add(TestIdentity.SubjectHeader, person);
        request.Headers.Add(TestIdentity.EmailHeader, person + "@acme.example");
        request.Headers.Add(TestIdentity.IssuerHeader, "https://id.acme.example");
        request.Headers.Add(TestIdentity.IssuedAtHeader, clock.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        prepare?.Invoke(request);
        using var client = CreateClient();
        return await Proposals.SendAsync(client, request);
    }

    /// <summary>What a run of the documentation repository asks with the token its forge signs, each claim replaced by the ones given.</summary>
    public Task<(HttpStatusCode Status, string Body, string? Type)> AsPipelineAsync(HttpMethod method, string route, IReadOnlyDictionary<string, object?>? claims = null)
    {
        var all = new Dictionary<string, object?> { ["repository"] = Docs, ["repository_id"] = DocsId.ToString(CultureInfo.InvariantCulture), ["event_name"] = "push" };
        foreach (var (name, value) in claims ?? new Dictionary<string, object?>())
        {
            all[name] = value;
        }

        return WithAsync(method, route, forge.WorkflowToken(SdkContractHost.Foundry, all));
    }

    /// <summary>What a bearer of this token asks.</summary>
    public async Task<(HttpStatusCode Status, string Body, string? Type)> WithAsync(HttpMethod method, string route, string bearer)
    {
        using var client = CreateClient();
        using var request = new HttpRequestMessage(method, route);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        using var answer = await client.SendAsync(request, Stop);
        return (answer.StatusCode, await answer.Content.ReadAsStringAsync(Stop), answer.Content.Headers.ContentType?.MediaType);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
            services.Replace(ServiceDescriptor.Singleton<IApiContractTextsGateway>(new Texts()));
        });
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static CatalogueEntry Owned(string api, string space) =>
        new(new ServedApi(ApiIdentity.Of(api, "2.4.0"), ApiProtocol.Rest), new ApiImport(ApiOwner.Of([new TeamSpaceId(space)]), new ImportDate(Decided)));

    private sealed class Texts : IApiContractTextsGateway
    {
        public ValueTask<ImportedContractText?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<ImportedContractText?>(
            new ImportedContractText("openapi.yaml", $"openapi: 3.0.3\ninfo: {{title: {api.Name.Value}, version: '{api.Version.Value}'}}\nservers:\n  - url: https://prod.acme.example\npaths: {{}}\n"));

        public ValueTask<CatalogueOperationDescription?> OperationsAsync(string content, CancellationToken cancellationToken) => ValueTask.FromResult<CatalogueOperationDescription?>(null);

        public ValueTask<CatalogueOperationDescription?> EventOperationsAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<CatalogueOperationDescription?>(null);
    }
}
