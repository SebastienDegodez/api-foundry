using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The traffic routes of the caller's team space (EP-014-S06) through the host: the flows bound to their contracts, the
/// candidates, the contract and the workflows built from traffic, the HAR import, the field divergences and their
/// follow-up, the path patterns and the coverage, each read from the caller's own traffic (§11 Isolation), with the
/// statuses and refusals of the HTTP API contract.
/// </summary>
public sealed class TrafficApiTest(TrafficHost host, TrafficSourcesHost sources) : IClassFixture<TrafficHost>, IClassFixture<TrafficSourcesHost>
{
    private const string OrderJson = """{"id":"42","status":"PAID","total":12.5}""";

    [Fact]
    public async Task A_flow_without_contract_is_listed_unmatched_and_the_sources_that_did_not_answer_named()
    {
        host.Export("binding-team", "orders-service", TrafficCall.Get("/orders/42", OrderJson));

        using var response = await host.SendAsync(HttpMethod.Get, "/api/traffic/bindings", "binding-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"apis":[],"unmatched":[{"service":"orders-service","host":null,"exchanges":1,"unknownApi":null}],"unlisted":0,"unnamed":0,"unreached":["microcks"]}""",
            await response.TextAsync());
    }

    [Fact]
    public async Task The_candidates_of_a_team_without_contract_are_none()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/traffic/candidates", "claims-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"apis":[],"unreached":["microcks"]}""", await response.TextAsync());
    }

    [Fact]
    public async Task Opening_candidates_names_the_api_and_finds_its_traffic()
    {
        using var unnamed = await host.SendAsync(HttpMethod.Post, "/api/traffic/candidates", "claims-team", new { apiName = "order-api" });
        using var unknown = await host.SendAsync(HttpMethod.Post, "/api/traffic/candidates", "claims-team", new { apiName = "order-api", apiVersion = "1.3" });

        Assert.Equal(HttpStatusCode.BadRequest, unnamed.StatusCode);
        var refusal = await unknown.AssertRefusedAsync(HttpStatusCode.NotFound, "TrafficCandidatesNotFound");
        Assert.Equal(["order-api 1.3"], refusal.GetProperty("parameters").Strings());
    }

    [Fact]
    public async Task The_contract_of_a_flow_is_previewed_then_downloaded_with_the_digest_of_its_preview()
    {
        sources.Export("orders-team", "orders-service", TrafficCall.Get("/orders/42", OrderJson), TrafficCall.Get("/orders/43", OrderJson));
        using var confirmed = await sources.SendAsync(HttpMethod.Post, "/api/traffic/path-patterns/confirmation", "orders-team", new { pattern = "/orders/{orderId}" });

        using var preview = await sources.SendAsync(HttpMethod.Get, "/api/traffic/contracts?flow=orders-service", "orders-team");
        var previewed = await preview.JsonAsync();
        var digest = previewed.GetProperty("digest").GetString()!;
        using var file = await sources.SendAsync(HttpMethod.Get, $"/api/traffic/contracts/file?flow=orders-service&previewed={Uri.EscapeDataString(digest)}", "orders-team");
        using var outdated = await sources.SendAsync(HttpMethod.Get, "/api/traffic/contracts/file?flow=orders-service&previewed=other", "orders-team");

        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        Assert.Equal("confirmed", (await confirmed.JsonAsync()).GetProperty("patterns")[0].GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.Equal("orders-service", previewed.GetProperty("contract").GetProperty("flow").GetString());
        Assert.Equal("GET /orders/{orderId} 2", Operation(previewed.GetProperty("contract").GetProperty("operations")[0]));
        Assert.False(previewed.GetProperty("contract").TryGetProperty("empty", out _));
        Assert.Equal(HttpStatusCode.OK, file.StatusCode);
        Assert.Equal("application/yaml", file.Content.Headers.ContentType!.MediaType);
        Assert.Equal($"attachment; filename=\"{previewed.GetProperty("file").GetString()}\"", file.Content.Headers.ContentDisposition!.ToString());
        Assert.Equal(previewed.GetProperty("contract").GetProperty("document").GetString(), await file.TextAsync());
        await outdated.AssertRefusedAsync(HttpStatusCode.Conflict, "TrafficContractOutdated");
    }

    [Fact]
    public async Task Before_its_patterns_are_confirmed_the_contract_of_a_flow_holds_only_patterns_to_confirm()
    {
        host.Export("shop-team", "orders-service", TrafficCall.Get("/orders/42", OrderJson), TrafficCall.Get("/orders/43", OrderJson));

        using var preview = await host.SendAsync(HttpMethod.Get, "/api/traffic/contracts?flow=orders-service", "shop-team");
        var previewed = await preview.JsonAsync();
        using var file = await host.SendAsync(HttpMethod.Get,
            $"/api/traffic/contracts/file?flow=orders-service&previewed={Uri.EscapeDataString(previewed.GetProperty("digest").GetString()!)}", "shop-team");

        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
        Assert.Equal("""[{"method":"GET","pattern":"/orders/{orderId}","calls":2}]""", previewed.GetProperty("contract").GetProperty("toConfirm").GetRawText());
        await file.AssertRefusedAsync(HttpStatusCode.Conflict, "TrafficContractEmpty");
    }

    [Fact]
    public async Task The_contract_of_a_flow_names_the_flow_and_finds_its_traffic()
    {
        using var unnamed = await host.SendAsync(HttpMethod.Get, "/api/traffic/contracts", "claims-team");
        using var unknown = await host.SendAsync(HttpMethod.Get, "/api/traffic/contracts?flow=nowhere", "claims-team");
        using var undigested = await host.SendAsync(HttpMethod.Get, "/api/traffic/contracts/file?flow=nowhere", "claims-team");

        Assert.Equal(HttpStatusCode.BadRequest, unnamed.StatusCode);
        await unknown.AssertRefusedAsync(HttpStatusCode.NotFound, "TrafficFlowNotFound");
        Assert.Equal(HttpStatusCode.BadRequest, undigested.StatusCode);
    }

    [Fact]
    public async Task The_workflows_from_traffic_read_an_uploaded_contract()
    {
        using var json = await host.SendAsync(HttpMethod.Post, "/api/workflows/traffic", "claims-team", new { contract = "order-api.yaml" });
        using var missing = await SendFormAsync(host, "/api/workflows/traffic", "claims-team", new MultipartFormDataContent { { new StringContent("X-Session"), "header" } });
        using var urlEncoded = await SendFormAsync(host, "/api/workflows/traffic", "claims-team", new FormUrlEncodedContent([new("header", "X-Session")]));

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, json.StatusCode);
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, urlEncoded.StatusCode);
        await missing.AssertRefusedAsync(HttpStatusCode.BadRequest, "ContractFileMissing");
    }

    [Fact]
    public async Task A_har_file_is_refused_with_its_reason_never_its_content()
    {
        using var empty = await SendBytesAsync(sources, "claims-team", []);
        using var broken = await SendBytesAsync(sources, "claims-team", [0x1f, 0x8b, 8, 0, 0, 0, 0, 0, 0, 0, 1, 2, 3]);
        using var notHar = await SendBytesAsync(sources, "claims-team", Encoding.UTF8.GetBytes("password=secret"));
        using var tooLarge = await SendBytesAsync(sources, "claims-team", new byte[TrafficSourcesHost.MaxHarFileSize + 1]);
        using var unreachable = await SendBytesAsync(host, "claims-team", Encoding.UTF8.GetBytes(Har()));

        await empty.AssertRefusedAsync(HttpStatusCode.BadRequest, "HarFileMissing");
        await broken.AssertRefusedAsync(HttpStatusCode.BadRequest, "HarNotReadable");
        Assert.DoesNotContain("secret", await notHar.TextAsync(), StringComparison.Ordinal);
        await notHar.AssertRefusedAsync(HttpStatusCode.BadRequest, "HarNotReadable");
        Assert.Equal(["0", "32"], (await tooLarge.AssertRefusedAsync(HttpStatusCode.RequestEntityTooLarge, "HarTooLarge")).GetProperty("parameters").Strings());
        var refusal = await unreachable.AssertRefusedAsync(HttpStatusCode.ServiceUnavailable, "HarContractSourcesUnreachable");
        Assert.Equal(["microcks"], refusal.GetProperty("parameters").Strings());
        Assert.Equal("30", unreachable.Headers.RetryAfter!.ToString());
    }

    // E2.17, §11 Innocuité: max-file-size, the gzip signature, the inflation limit (32 times its size, at least 1 MiB)
    [Fact]
    public async Task A_har_file_is_read_up_to_its_size_gzip_or_not_and_never_inflated_past_its_limit()
    {
        using var exactlyTheSize = await SendBytesAsync(sources, "claims-team", Encoding.UTF8.GetBytes(Har().PadRight(TrafficSourcesHost.MaxHarFileSize)));
        using var gzip = await SendBytesAsync(sources, "claims-team", Gzip(Har()));
        using var oneByte = await SendBytesAsync(sources, "claims-team", "{"u8.ToArray());
        using var inflatingTooFar = await SendBytesAsync(sources, "claims-team", Gzip(Har().PadRight(1_100_000)));

        foreach (var read in new[] { exactlyTheSize, gzip })
        {
            Assert.Equal((HttpStatusCode.OK, """{"exchanges":0,"ignored":1,"incomplete":0}"""), (read.StatusCode, await read.TextAsync()));
        }

        await oneByte.AssertRefusedAsync(HttpStatusCode.BadRequest, "HarNotReadable");
        Assert.Equal(["0", "32"], (await inflatingTooFar.AssertRefusedAsync(HttpStatusCode.RequestEntityTooLarge, "HarTooLarge")).GetProperty("parameters").Strings());
    }

    [Fact]
    public async Task A_har_file_that_carries_credentials_is_refused_naming_them_never_their_values()
    {
        using var response = await SendBytesAsync(sources, "claims-team", Encoding.UTF8.GetBytes(HarWithCredentials()));

        var refusal = await response.AssertRefusedAsync(HttpStatusCode.UnprocessableEntity, "HarCarriesCredentials");
        var named = Assert.Single(refusal.GetProperty("parameters").Strings());
        Assert.Contains("authorization", named, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("api_key", named, StringComparison.Ordinal);
        Assert.Contains(named, refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
        Assert.DoesNotContain("s3cr3t", await response.TextAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_har_file_keeps_only_the_calls_to_the_hosts_of_the_teams_contracts()
    {
        using var response = await SendBytesAsync(sources, "claims-team", Encoding.UTF8.GetBytes(Har()));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("""{"exchanges":0,"ignored":1,"incomplete":0}""", await response.TextAsync());
    }

    [Fact]
    public async Task The_divergences_and_their_follow_up_are_read_by_the_teams_own_settings()
    {
        using var divergences = await host.SendAsync(HttpMethod.Get, "/api/traffic/divergences", "follow-up-team");
        using var followUps = await host.SendAsync(HttpMethod.Get, "/api/traffic/divergences/follow-ups", "follow-up-team");

        Assert.Equal(HttpStatusCode.OK, divergences.StatusCode);
        Assert.Equal("diff.classifier v1", (await divergences.JsonAsync()).GetProperty("algorithm").GetString());
        Assert.Equal(HttpStatusCode.OK, followUps.StatusCode);
        var followed = await followUps.JsonAsync();
        Assert.Equal("alert-pr-on-demand", followed.GetProperty("mode").GetString());
        Assert.Equal("documented-only", followed.GetProperty("update").GetString());
        Assert.Contains(followed.GetProperty("rules").EnumerateArray(),
            rule => rule.GetProperty("rule").GetString() == "header-not-declared" && rule.GetProperty("treatment").GetString() == "ignore");
    }

    [Fact]
    public async Task A_decision_on_a_divergence_names_it_whole_and_a_known_choice()
    {
        var divergence = new { apiName = "order-api", apiVersion = "1.3", operation = "GET /orders/{orderId}", part = "response.200", location = "body", field = "status", rule = "value-outside-enum" };
        using var incomplete = await host.SendAsync(HttpMethod.Post, "/api/traffic/divergences/decisions", "follow-up-team", divergence);
        using var unknownChoice = await host.SendAsync(HttpMethod.Post, "/api/traffic/divergences/decisions", "follow-up-team", Decision(divergence, "maybe"));
        using var unknown = await host.SendAsync(HttpMethod.Post, "/api/traffic/divergences/decisions", "follow-up-team", Decision(divergence, "contract-outdated"));

        Assert.Equal(HttpStatusCode.BadRequest, incomplete.StatusCode);
        await unknownChoice.AssertRefusedAsync(HttpStatusCode.BadRequest, "DivergenceChoiceUnknown");
        await unknown.AssertRefusedAsync(HttpStatusCode.NotFound, "DivergenceNotFound");
    }

    [Fact]
    public async Task The_test_and_the_update_of_a_contract_name_its_api_and_a_divergence_it_shows()
    {
        using var unnamed = await host.SendAsync(HttpMethod.Get, "/api/traffic/divergences/test-proposal?api=order-api", "follow-up-team");
        using var test = await host.SendAsync(HttpMethod.Get, "/api/traffic/divergences/test-proposal?api=order-api&version=1.3&operation=GET%20%2Forders", "follow-up-team");
        using var update = await host.SendAsync(HttpMethod.Get, "/api/traffic/divergences/contract-update?api=order-api&version=1.3", "follow-up-team");
        using var undigested = await host.SendAsync(HttpMethod.Post, "/api/traffic/divergences/contract-update/pull-request?api=order-api&version=1.3", "follow-up-team");
        using var unversioned = await host.SendAsync(HttpMethod.Post, "/api/traffic/divergences/contract-update/pull-request?api=order-api&digest=d", "follow-up-team");

        Assert.Equal(HttpStatusCode.BadRequest, unnamed.StatusCode);
        await test.AssertRefusedAsync(HttpStatusCode.NotFound, "DivergenceNotFound");
        await update.AssertRefusedAsync(HttpStatusCode.NotFound, "DivergenceNotFound");
        await undigested.AssertRefusedAsync(HttpStatusCode.BadRequest, "PreviewDigestMissing");
        Assert.Equal(HttpStatusCode.BadRequest, unversioned.StatusCode);
    }

    [Fact]
    public async Task The_update_pull_request_of_a_contract_the_team_does_not_hold_is_refused()
    {
        using var unknown = await host.SendAsync(HttpMethod.Post, "/api/traffic/divergences/contract-update/pull-request?api=order-api&version=1.3&digest=d", "follow-up-team");

        await unknown.AssertRefusedAsync(HttpStatusCode.NotFound, "DivergenceNotFound");
    }

    [Fact]
    public async Task The_path_patterns_of_the_traffic_are_listed_and_confirmed()
    {
        host.Export("journeys-team", "orders-service", TrafficCall.Get("/orders/42", OrderJson), TrafficCall.Get("/orders/43", OrderJson));

        using var patterns = await host.SendAsync(HttpMethod.Get, "/api/traffic/path-patterns", "journeys-team");
        var listed = await patterns.JsonAsync();
        var pattern = listed.GetProperty("patterns")[0].GetProperty("pattern").GetString();
        using var unnamed = await host.SendAsync(HttpMethod.Post, "/api/traffic/path-patterns/confirmation", "journeys-team", new { corrected = "/x" });
        using var uncorrected = await host.SendAsync(HttpMethod.Post, "/api/traffic/path-patterns/correction", "journeys-team", new { pattern });
        using var unknown = await host.SendAsync(HttpMethod.Post, "/api/traffic/path-patterns/confirmation", "journeys-team", new { pattern = "/nowhere/{id}" });
        using var confirmed = await host.SendAsync(HttpMethod.Post, "/api/traffic/path-patterns/confirmation", "journeys-team", new { pattern });

        Assert.Equal(HttpStatusCode.OK, patterns.StatusCode);
        Assert.Equal("path.naming v2", listed.GetProperty("algorithm").GetString());
        Assert.Equal("proposed", listed.GetProperty("patterns")[0].GetProperty("status").GetString());
        Assert.Equal(2, listed.GetProperty("patterns")[0].GetProperty("calls").GetInt32());
        Assert.Equal(HttpStatusCode.BadRequest, unnamed.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, uncorrected.StatusCode);
        await unknown.AssertRefusedAsync(HttpStatusCode.NotFound, "PathPatternNotFound");
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        var afterConfirmation = await confirmed.JsonAsync();
        var decided = afterConfirmation.GetProperty("patterns")[0];
        Assert.Equal("confirmed", decided.GetProperty("status").GetString());
        var decision = afterConfirmation.GetProperty("decisions")[0];
        Assert.Equal(("confirmed", pattern), (decision.GetProperty("decision").GetString(), decision.GetProperty("pattern").GetString()));
    }

    // E2.12: a pattern corrected by the team, the correction in its journal
    [Fact]
    public async Task A_path_pattern_is_corrected_and_the_correction_kept_in_the_journal()
    {
        host.Export("traffic-journeys-team", "invoices-service", TrafficCall.Get("/invoices/7", OrderJson), TrafficCall.Get("/invoices/8", OrderJson));
        using var patterns = await host.SendAsync(HttpMethod.Get, "/api/traffic/path-patterns", "traffic-journeys-team");
        var pattern = (await patterns.JsonAsync()).GetProperty("patterns")[0].GetProperty("pattern").GetString();

        using var corrected = await host.SendAsync(HttpMethod.Post, "/api/traffic/path-patterns/correction", "traffic-journeys-team", new { pattern, corrected = " /invoices/{number} " });

        Assert.Equal(HttpStatusCode.OK, corrected.StatusCode);
        var listed = await corrected.JsonAsync();
        Assert.Contains(listed.GetProperty("patterns").EnumerateArray(), corrected => corrected.GetProperty("status").GetString() == "corrected");
        var decision = listed.GetProperty("decisions")[0];
        Assert.Equal(
            ("corrected", pattern, "/invoices/{number}"),
            (decision.GetProperty("decision").GetString(), decision.GetProperty("pattern").GetString(), decision.GetProperty("corrected").GetString()));
    }

    // E2.5, PRD §19 zone 3: a listener that never received traffic is not receiving, though its team did not switch it off
    [Fact]
    public async Task A_listener_that_never_received_traffic_is_not_receiving()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/traffic", "minimal-team");

        var listener = await response.JsonAsync();
        Assert.Equal((false, false), (listener.GetProperty("receiving").GetBoolean(), listener.GetProperty("switchedOff").GetBoolean()));
    }

    [Fact]
    public async Task The_coverage_of_the_contracts_by_their_traffic_is_measured_on_the_teams_window()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/traffic/coverage", "coverage-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var coverage = await response.JsonAsync();
        Assert.Equal(JsonValueKind.Number, coverage.GetProperty("windowDays").ValueKind);
        Assert.Equal(["microcks"], coverage.GetProperty("unreached").Strings());
    }

    [Fact]
    public async Task An_anonymous_caller_reads_no_traffic()
    {
        using var response = await host.SendAsync(HttpMethod.Get, "/api/traffic/bindings", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static string Operation(JsonElement operation) =>
        $"{operation.GetProperty("method").GetString()} {operation.GetProperty("path").GetString()} {operation.GetProperty("calls").GetInt32()}";

    private static object Decision(object divergence, string choice)
    {
        var fields = JsonSerializer.SerializeToElement(divergence).EnumerateObject().ToDictionary(field => field.Name, field => (object?)field.Value.GetString());
        fields["choice"] = choice;
        return fields;
    }

    private static string Har() => """
        {"log":{"version":"1.2","entries":[{"request":{"method":"GET","url":"https://elsewhere.example.com/orders/42","headers":[],"queryString":[]},
        "response":{"status":200,"headers":[],"content":{"mimeType":"application/json","text":"{\"id\":\"42\"}"}}}]}}
        """;

    private static string HarWithCredentials() => """
        {"log":{"version":"1.2","entries":[{"request":{"method":"GET","url":"https://elsewhere.example.com/orders/42?api_key=s3cr3t",
        "headers":[{"name":"Authorization","value":"Bearer s3cr3t"}],"queryString":[{"name":"api_key","value":"s3cr3t"}]},
        "response":{"status":200,"headers":[],"content":{"mimeType":"application/json","text":"{\"id\":\"42\"}"}}}]}}
        """;

    private static byte[] Gzip(string text)
    {
        using var compressed = new MemoryStream();
        using (var gzip = new GZipStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            gzip.Write(Encoding.UTF8.GetBytes(text));
        }

        return compressed.ToArray();
    }

    private static async Task<HttpResponseMessage> SendBytesAsync(FoundryHost host, string groups, byte[] body)
    {
        var content = new ByteArrayContent(body);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return await SendFormAsync(host, "/api/traffic/har", groups, content);
    }

    private static async Task<HttpResponseMessage> SendFormAsync(FoundryHost host, string path, string groups, HttpContent content)
    {
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = content };
        request.Headers.Add(TestIdentity.Header, groups);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
