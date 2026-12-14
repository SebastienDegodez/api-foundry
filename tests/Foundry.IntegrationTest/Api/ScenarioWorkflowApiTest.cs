using System.Net;
using System.Text;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The Arazzo workflows built from Gherkin scenarios (EP-014-S03, E3.3, E3.7), with the real adapters: the Gherkin
/// reader of the reference <c>order-flow.feature</c>, the <c>.foundry/mappings.yaml</c> of journeys-team, the reading of
/// the reference Order API 1.3 and the checks of E1.10. A workflow leaves only as previewed; a file that is not UTF-8 is
/// counted, not an error.
/// </summary>
public sealed class ScenarioWorkflowApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Team = "journeys-team";
    private const string Feature = "features/order-flow.feature";
    private const string Pay = Feature + "#payer-une-commande";
    private static readonly string[] DownloadFields = ["workflow", "previewed"];

    [Fact]
    public async Task The_scenario_of_paying_an_order_is_built_into_a_checked_workflow()
    {
        var (status, preview) = await Post("", Uploads());

        Assert.Equal(HttpStatusCode.OK, status);
        var pay = Workflows(preview).Single(workflow => workflow.GetProperty("scenario").GetString() == Pay);
        Assert.True(pay.GetProperty("built").GetBoolean(), preview.GetRawText());
        Assert.Equal("arazzo/payer-une-commande.arazzo.yaml", pay.GetProperty("file").GetString());
        var delivery = Assert.Single(preview.GetProperty("deliveries").EnumerateArray());
        Assert.Equal(Pay, delivery.GetProperty("scenario").GetString());
        Assert.Equal(64, delivery.GetProperty("digest").GetString()!.Length);
        Assert.True(delivery.GetProperty("checks").TryGetProperty("deliverable", out _));
        Assert.Equal(string.Empty, preview.GetProperty("links").GetProperty("digest").GetString());
    }

    [Fact]
    public async Task A_step_without_operation_is_flagged_and_its_workflow_is_not_built()
    {
        var (_, preview) = await Post("", Uploads());

        var cancel = Workflows(preview).Single(workflow => workflow.GetProperty("name").GetString() == "Annuler une commande payée");
        Assert.False(cancel.GetProperty("built").GetBoolean());
        var flagged = Assert.Single(cancel.GetProperty("steps").EnumerateArray(), step => step.GetProperty("flag").GetString() != string.Empty);
        Assert.Equal(("NoOperation", "DELETE /orders/{orderId}"), (flagged.GetProperty("flag").GetString(), flagged.GetProperty("detail").GetString()));
    }

    [Fact]
    public async Task Feature_files_all_read_leave_nothing_unread()
    {
        var (status, preview) = await Post("", Uploads());

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("[]", preview.GetProperty("workflows").GetProperty("unread").GetRawText());
    }

    [Fact]
    public async Task A_feature_file_that_is_not_UTF8_text_is_counted_unread()
    {
        var form = Uploads();
        form.Add(new ByteArrayContent([(byte)'F', (byte)'e', 0xE9, 0xFF]), "features", "latin.feature");
        form.Add(new StringContent("features/latin.feature"), "featurePaths");

        var (status, preview) = await Post("", form);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("""[{"kind":"feature","count":1}]""", preview.GetProperty("workflows").GetProperty("unread").GetRawText());
    }

    [Fact]
    public async Task The_workflow_is_downloaded_only_as_previewed()
    {
        var outdated = Uploads();
        outdated.Add(new StringContent("payer-une-commande"), "workflow");
        outdated.Add(new StringContent(new string('0', 64)), "previewed");
        var (refused, refusal) = await Post("/file", outdated);
        Assert.Equal((HttpStatusCode.Conflict, "ScenarioWorkflowOutdated"), (refused, Proposals.Refusal(refusal)));

        var (_, preview) = await Post("", Uploads());
        var digest = preview.GetProperty("deliveries")[0].GetProperty("digest").GetString()!;
        var form = Uploads();
        form.Add(new StringContent("payer-une-commande"), "workflow");
        form.Add(new StringContent(digest), "previewed");
        using var client = host.CreateClient();
        using var request = Proposals.Request(HttpMethod.Post, "/api/workflows/scenarios/file", Team);
        request.Content = form;
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("attachment; filename=\"payer-une-commande.arazzo.yaml\"", response.Content.Headers.ContentDisposition?.ToString() ?? response.Headers.GetValues("Content-Disposition").Single());
        Assert.Equal(Workflows(preview).Single(workflow => workflow.GetProperty("scenario").GetString() == Pay).GetProperty("document").GetString(),
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("/file", "workflow")]
    [InlineData("/file", "previewed")]
    [InlineData("/contract", "previewed")]
    public async Task A_download_without_its_workflow_or_digest_is_a_bad_request_naming_it(string route, string missing)
    {
        var form = Uploads();
        foreach (var field in DownloadFields.Where(field => field != missing))
        {
            form.Add(new StringContent("payer-une-commande"), field);
        }

        var (status, refusal) = await Post(route, form);

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (status, Proposals.Refusal(refusal)));
        Assert.Equal([missing], refusal.GetProperty("parameters").Strings());
    }

    [Fact]
    public async Task Links_no_longer_proposed_are_not_downloaded()
    {
        var form = Uploads();
        form.Add(new StringContent(new string('0', 64)), "previewed");

        var (status, refusal) = await Post("/contract", form);

        Assert.Equal((HttpStatusCode.Conflict, "ContractLinksOutdated"), (status, Proposals.Refusal(refusal)));
        Assert.Contains("order-api-1.3.yaml", refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/file")]
    [InlineData("/contract")]
    public async Task A_workflow_needs_a_contract_file(string route)
    {
        var (status, refusal) = await Post(route, new MultipartFormDataContent { { Bytes(Feature), "features", "order-flow.feature" } });

        Assert.Equal((HttpStatusCode.BadRequest, "ContractFileMissing"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_workflow_needs_a_multipart_form()
    {
        var (status, _) = await Post("", new StringContent("{}", Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, status);
    }

    [Fact]
    public async Task A_team_space_the_caller_does_not_belong_to_is_refused()
    {
        using var client = host.CreateClient();
        var request = Proposals.Request(HttpMethod.Post, "/api/workflows/scenarios", Team);
        request.Headers.Add("Foundry-Team-Space", "payments-team");
        request.Content = Uploads();

        var (status, refusal) = await Proposals.SendAsync(client, request);

        Assert.Equal((HttpStatusCode.Forbidden, "NotATeamSpaceMember"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task An_upload_past_ten_megabytes_is_too_large()
    {
        var form = Uploads();
        form.Add(new ByteArrayContent(new byte[(10 * 1024 * 1024) + 1]), "features", "large.feature");

        var (status, _) = await Post("", form);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, status);
    }

    private static IEnumerable<JsonElement> Workflows(JsonElement preview) => preview.GetProperty("workflows").GetProperty("workflows").EnumerateArray();

    private static ByteArrayContent Bytes(string path) =>
        new(File.ReadAllBytes(Containers.SharedInfrastructure.Simulation("reference/arazzo-order-flow/" + path)));

    private static MultipartFormDataContent Uploads() => new()
    {
        { Bytes("order-api-1.3.yaml"), "contract", "order-api-1.3.yaml" },
        { Bytes(Feature), "features", "order-flow.feature" },
        { new StringContent(Feature), "featurePaths" },
    };

    private async Task<(HttpStatusCode Status, JsonElement Body)> Post(string route, HttpContent content)
    {
        using var client = host.CreateClient();
        var request = Proposals.Request(HttpMethod.Post, "/api/workflows/scenarios" + route, Team);
        request.Content = content;
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return (response.StatusCode, text.Length == 0 || text[0] != '{' ? default : JsonDocument.Parse(text).RootElement.Clone());
    }
}
