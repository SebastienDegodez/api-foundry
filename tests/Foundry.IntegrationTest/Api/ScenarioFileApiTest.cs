using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// Step 2 of Generate (EP-014-S03, E1.3): one attached feature file checked against the chosen contract (<c>POST
/// /api/proposals/scenarios/check</c>) with the real Gherkin and OpenAPI readers: Claims API 0.9 and its
/// <c>claims.feature</c> (3 scenarios linked to 3 operations); each refusal names the file, nothing is stored.
/// </summary>
public sealed class ScenarioFileApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Dataset = "reference/claims-api-0.9-scenarios/";
    private const string FeaturePath = "features/claims.feature";

    [Fact]
    public async Task The_attached_feature_is_checked_against_the_chosen_contract()
    {
        var form = Check("claims.feature", Bytes("features/claims.feature"));
        form.Add(new StringContent(FeaturePath), "featurePath");

        var (status, summary) = await Post(form);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("""{"path":"features/claims.feature","scenarios":3,"linkedOperations":3}""", summary.GetRawText());
    }

    [Fact]
    public async Task A_feature_file_with_a_byte_order_mark_is_read_like_any_other()
    {
        var (status, summary) = await Post(Check("claims.feature", [0xEF, 0xBB, 0xBF, .. Bytes("features/claims.feature")]));

        Assert.Equal((HttpStatusCode.OK, "claims.feature", 3), (status, summary.GetProperty("path").GetString(), summary.GetProperty("scenarios").GetInt32()));
    }

    [Fact]
    public async Task A_check_without_file_is_a_bad_request()
    {
        var (status, refusal) = await Post(new MultipartFormDataContent { { new ByteArrayContent(Bytes("claims-api-0.9.yaml")), "contract", "claims-api-0.9.yaml" } });

        Assert.Equal((HttpStatusCode.BadRequest, "ScenarioFileMissing"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_file_without_scenario_is_refused_naming_it()
    {
        var (status, refusal) = await Post(Check("claims-api-0.9.yaml", Bytes("claims-api-0.9.yaml")));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ScenarioFileWithoutScenario"), (status, Proposals.Refusal(refusal)));
        Assert.Equal("claims-api-0.9.yaml holds no Gherkin scenario Foundry can read", refusal.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task A_file_that_is_not_UTF8_text_is_refused_naming_it()
    {
        var (status, refusal) = await Post(Check("binary.feature", [0xC3, 0x28, 0xFF]));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ScenarioFileNotText"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["binary.feature"], refusal.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()));
    }

    [Fact]
    public async Task A_file_longer_than_the_bound_is_refused_unread()
    {
        var (status, refusal) = await Post(Check("long.feature", Encoding.UTF8.GetBytes("Feature: Long\n  Scenario: Long\n    When " + new string('a', 256 * 1024 * 4) + "\n")));

        Assert.Equal((HttpStatusCode.RequestEntityTooLarge, "ScenarioFileTooLong"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_file_of_four_times_the_bound_in_bytes_is_read_then_refused_when_not_text()
    {
        var (status, refusal) = await Post(Check("binary.feature", NotText(MostBytes)));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ScenarioFileNotText"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_file_past_four_times_the_bound_in_bytes_is_refused_before_it_is_read()
    {
        var (status, refusal) = await Post(Check("binary.feature", NotText(MostBytes + 1)));

        Assert.Equal((HttpStatusCode.RequestEntityTooLarge, "ScenarioFileTooLong"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["binary.feature", "262144"], refusal.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()));
        Assert.False(string.IsNullOrWhiteSpace(refusal.GetProperty("detail").GetString()));
    }

    [Fact]
    public async Task A_blank_file_holds_no_scenario()
    {
        var (status, refusal) = await Post(Check("blank.feature", Encoding.UTF8.GetBytes(" \n\n")));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "ScenarioFileWithoutScenario"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(["blank.feature"], refusal.GetProperty("parameters").EnumerateArray().Select(parameter => parameter.GetString()));
    }

    [Fact]
    public async Task A_file_sent_without_a_name_nor_a_path_is_named_by_its_rank()
    {
        // A blank file name, as no client library writes it but a hand-made request may.
        var feature = new ByteArrayContent(Bytes("features/claims.feature"));
        feature.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "\"feature\"", FileName = "\" \"" };
        var form = new MultipartFormDataContent { { new ByteArrayContent(Bytes("claims-api-0.9.yaml")), "contract", "claims-api-0.9.yaml" } };
        form.Add(feature);

        var (status, summary) = await Post(form);

        Assert.Equal((HttpStatusCode.OK, "feature-1"), (status, summary.GetProperty("path").GetString()));
    }

    [Fact]
    public async Task A_check_against_an_imported_API_needs_Microcks()
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent("Order API"), "name" },
            { new StringContent("1.3"), "version" },
            { new ByteArrayContent(Bytes("features/claims.feature")), "feature", "claims.feature" },
        };

        var (status, refusal) = await Post(form);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "MicrocksUnavailable"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_check_without_contract_is_a_bad_request()
    {
        var (status, refusal) = await Post(new MultipartFormDataContent { { new ByteArrayContent(Bytes("features/claims.feature")), "feature", "claims.feature" } });

        Assert.Equal((HttpStatusCode.BadRequest, "ContractFileMissing"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_check_needs_a_multipart_form()
    {
        var (status, refusal) = await Post(new FormUrlEncodedContent([new("name", "Order API")]));

        Assert.Equal((HttpStatusCode.UnsupportedMediaType, "UnsupportedMediaType"), (status, Proposals.Refusal(refusal)));
    }

    /// <summary>Four times the longest feature file, in bytes: the most a check reads.</summary>
    private const int MostBytes = 4 * 256 * 1024;

    /// <summary>That many bytes that are no UTF-8 text.</summary>
    private static byte[] NotText(int length) => Enumerable.Repeat((byte)0xFF, length).ToArray();

    private static byte[] Bytes(string path) => File.ReadAllBytes(Containers.SharedInfrastructure.Simulation(Dataset + path));

    private static MultipartFormDataContent Check(string name, byte[] feature) => new()
    {
        { new ByteArrayContent(Bytes("claims-api-0.9.yaml")), "contract", "claims-api-0.9.yaml" },
        { new ByteArrayContent(feature), "feature", name },
    };

    private async Task<(HttpStatusCode Status, JsonElement Body)> Post(HttpContent content)
    {
        using var client = host.CreateClient();
        var request = Proposals.Request(HttpMethod.Post, "/api/proposals/scenarios/check", "qa-team");
        request.Content = content;
        return await Proposals.SendAsync(client, request);
    }
}
