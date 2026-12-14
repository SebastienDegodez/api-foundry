using System.Net;
using System.Text;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The generation routes (EP-014-S04): what they cannot generate from is refused, and a contract upload generated end to
/// end on the host's own reader, APIExamples writer and seeded draws (201, the proposal and its items).
/// </summary>
public sealed class ProposalGenerationApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    [Fact]
    public async Task A_generation_without_contract_file_is_a_bad_request()
    {
        var (status, refusal) = await Post("/api/proposals", new MultipartFormDataContent { { new StringContent("nominal"), "technique" } });

        Assert.Equal((HttpStatusCode.BadRequest, "ContractFileMissing"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_contract_that_is_not_UTF8_text_is_unreadable()
    {
        var (status, refusal) = await Post("/api/proposals", Contract([0xC3, 0x28]));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ContractNotReadable"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_contract_without_API_title_is_not_supported()
    {
        var (status, refusal) = await Post("/api/proposals", Contract(Encoding.UTF8.GetBytes("openapi: 3.0.3\n")));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ContractNotSupported"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task An_uploaded_contract_is_generated_into_a_proposal_to_review()
    {
        var contract = await File.ReadAllBytesAsync(Containers.SharedInfrastructure.Simulation("reference/order-api-1.3-microcks/order-api-1.3.yaml"), TestContext.Current.CancellationToken);
        var form = Contract(contract);
        form.Add(new StringContent("nominal"), "technique");

        var (status, proposal) = await Post("/api/proposals", form);

        Assert.Equal(HttpStatusCode.Created, status);
        Assert.Equal(("Order API", "1.3"), (proposal.GetProperty("apiName").GetString(), proposal.GetProperty("apiVersion").GetString()));
        Assert.NotEmpty(proposal.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task A_generation_needs_a_form()
    {
        var (status, _) = await Post("/api/proposals", new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, status);
    }

    [Fact]
    public async Task A_contract_upload_needs_a_multipart_form()
    {
        var (status, _) = await Post("/api/proposals", new FormUrlEncodedContent([new("technique", "nominal")]));

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, status);
    }

    [Fact]
    public async Task A_generation_from_scenarios_without_contract_is_a_bad_request()
    {
        var (status, refusal) = await Post("/api/proposals/scenarios", new MultipartFormDataContent
        {
            { new ByteArrayContent(Encoding.UTF8.GetBytes("Feature: orders\n  Scenario: read\n")), "features", "orders.feature" },
        });

        Assert.Equal((HttpStatusCode.BadRequest, "ContractFileMissing"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task More_than_twenty_feature_files_are_refused()
    {
        var form = Contract(Encoding.UTF8.GetBytes("openapi: 3.0.3\n"));
        foreach (var rank in Enumerable.Range(1, 21))
        {
            form.Add(new ByteArrayContent(Encoding.UTF8.GetBytes("Feature: f\n")), "features", $"f{rank}.feature");
        }

        var (status, refusal) = await Post("/api/proposals/scenarios", form);

        Assert.Equal((HttpStatusCode.RequestEntityTooLarge, "TooManyScenarioFiles"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task More_than_twenty_feature_files_are_refused_before_any_is_read()
    {
        var form = Contract(Encoding.UTF8.GetBytes("openapi: 3.0.3\n"));
        foreach (var rank in Enumerable.Range(1, 21))
        {
            form.Add(new ByteArrayContent([0xC3, 0x28]), "features", $"f{rank}.feature");
        }

        var (status, refusal) = await Post("/api/proposals/scenarios", form);

        Assert.Equal((HttpStatusCode.RequestEntityTooLarge, "TooManyScenarioFiles"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["20"], refusal.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()));
    }

    [Fact]
    public async Task Twenty_feature_files_up_to_four_times_the_bound_in_bytes_are_generated_named_by_their_paths()
    {
        var form = new MultipartFormDataContent
        {
            { new ByteArrayContent(Claims("claims-api-0.9.yaml")), "contract", "claims-api-0.9.yaml" },
            { new ByteArrayContent(Claims("features/claims.feature")), "features", "claims.feature" },
            { new StringContent("features/claims.feature"), "featurePaths" },
            { new ByteArrayContent(NotText(MostBytes)), "features", "largest.feature" },
        };
        foreach (var rank in Enumerable.Range(1, 18))
        {
            form.Add(new ByteArrayContent(NotText(2)), "features", $"f{rank}.feature");
        }

        using var client = host.CreateClient();
        var request = Proposals.Request(HttpMethod.Post, "/api/proposals/scenarios");
        request.Content = form;
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var created = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement;

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var id = created.GetProperty("proposal").GetProperty("proposalId").GetString();
        Assert.Equal("/api/proposals/" + id, response.Headers.Location?.OriginalString);
        var links = created.GetProperty("coverage").GetProperty("links").EnumerateArray().ToList();
        Assert.NotEmpty(links);
        Assert.All(links, link => Assert.StartsWith("features/claims.feature#", link.GetProperty("scenario").GetString(), StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_feature_file_past_four_times_the_bound_in_bytes_is_refused_before_it_is_read()
    {
        var form = Contract(Encoding.UTF8.GetBytes("openapi: 3.0.3\n"));
        form.Add(new ByteArrayContent(NotText(MostBytes + 1)), "features", "largest.feature");

        var (status, refusal) = await Post("/api/proposals/scenarios", form);

        Assert.Equal((HttpStatusCode.RequestEntityTooLarge, "ScenarioFileTooLong"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["largest.feature", "262144"], refusal.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()));
    }

    [Fact]
    public async Task A_generation_from_a_repository_needs_a_form()
    {
        var (status, _) = await Post("/api/proposals/repository", new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, status);
    }

    [Fact]
    public async Task A_generation_from_an_imported_API_needs_Microcks()
    {
        var (status, refusal) = await Post("/api/proposals/microcks", new FormUrlEncodedContent([new("name", "Order API"), new("version", "1.3")]));

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "MicrocksUnavailable"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_generation_from_an_imported_API_names_it_by_its_name_and_its_version()
    {
        var (unnamed, nameless) = await Post("/api/proposals/microcks", new FormUrlEncodedContent([new("version", "1.3")]));
        var (unversioned, versionless) = await Post("/api/proposals/microcks", new FormUrlEncodedContent([new("name", "Order API"), new("version", " ")]));

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (unnamed, Proposals.Refusal(nameless)));
        Assert.Equal(["name"], nameless.GetProperty("parameters").Strings());
        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (unversioned, Proposals.Refusal(versionless)));
        Assert.Equal(["version"], versionless.GetProperty("parameters").Strings());
    }

    [Fact]
    public async Task A_technique_Foundry_does_not_offer_is_refused_before_Microcks_is_asked()
    {
        var (status, refusal) = await Post("/api/proposals/microcks", new FormUrlEncodedContent([new("name", "Order API"), new("version", "1.3"), new("technique", "mutation")]));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "TechniqueNotSupported"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["mutation"], refusal.GetProperty("parameters").Strings());
    }

    [Fact]
    public async Task A_generation_from_a_repository_reads_it_on_the_forge_the_form_names()
    {
        var (status, refusal) = await Post("/api/proposals/repository", new FormUrlEncodedContent(
            [new("forge", "gitlab"), new("repository", "payments/order-api"), new("branch", "main"), new("path", "openapi/order-api.yaml")]));

        Assert.Equal((HttpStatusCode.BadRequest, "RepositoryLocationInvalid"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["gitlab"], refusal.GetProperty("parameters").Strings());
    }

    [Fact]
    public async Task A_generation_from_scenarios_reads_the_uploaded_contract_before_the_API_the_form_names()
    {
        var form = new MultipartFormDataContent
        {
            { new ByteArrayContent(Claims("claims-api-0.9.yaml")), "contract", "claims-api-0.9.yaml" },
            { new ByteArrayContent(Claims("features/claims.feature")), "features", "claims.feature" },
            { new StringContent("Order API"), "name" },
            { new StringContent("1.3"), "version" },
        };

        var (status, _) = await Post("/api/proposals/scenarios", form);

        // The API the form names is in Microcks, which this host does not reach: read, it would answer MicrocksUnavailable.
        Assert.Equal(HttpStatusCode.Created, status);
    }

    [Fact]
    public async Task A_generation_from_a_repository_the_team_does_not_reach_is_refused()
    {
        var (status, refusal) = await Post("/api/proposals/repository", new FormUrlEncodedContent(
            [new("repository", "payments/order-api"), new("branch", "main"), new("path", "openapi/order-api.yaml")]));

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Equal("RepositoryContractNotFound", Proposals.Refusal(refusal));
    }

    /// <summary>Four times the longest feature file, in bytes: the most a generation reads of one file.</summary>
    private const int MostBytes = 4 * 256 * 1024;

    /// <summary>That many bytes that are no UTF-8 text.</summary>
    private static byte[] NotText(int length) => Enumerable.Repeat((byte)0xFF, length).ToArray();

    private static byte[] Claims(string path) => File.ReadAllBytes(Containers.SharedInfrastructure.Simulation("reference/claims-api-0.9-scenarios/" + path));

    private static MultipartFormDataContent Contract(byte[] content) => new() { { new ByteArrayContent(content), "contract", "order-api-1.3.yaml" } };

    private async Task<(HttpStatusCode Status, JsonElement Body)> Post(string route, HttpContent content)
    {
        using var client = host.CreateClient();
        var request = Proposals.Request(HttpMethod.Post, route);
        request.Content = content;
        return await Proposals.SendAsync(client, request);
    }
}
