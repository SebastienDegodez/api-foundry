using System.Diagnostics;
using System.Net.Sockets;
using System.Net;
using System.Text;
using Foundry.Application.Design.Published;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;
using Foundry.UnitTest.Forges;

namespace Foundry.UnitTest.ApiOwnerships;

/// <summary>
/// What the reader of Microcks does with what a Microcks answers: against a local server that answers exactly the bytes, status
/// and headers the test says (no redirect followed, a body read as a lenient JSON tree, a token lifetime never an overflow).
/// </summary>
public sealed class MicrocksReadsTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task A_redirect_is_not_followed_it_is_Microcks_unavailable()
    {
        using var elsewhere = new Answers((_, _) => Json("[{\"name\":\"Order API\",\"version\":\"1.0\",\"type\":\"REST\",\"id\":\"1\"}]"));
        using var microcks = new Answers((_, _) => new Answer(302, [("Location", elsewhere.Url + "api/services")], []));

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken).AsTask());
        Assert.Empty(elsewhere.Requests);
    }

    [Theory]
    [InlineData(404)]
    [InlineData(500)]
    [InlineData(301)]
    public async Task An_answer_that_is_not_2xx_is_Microcks_unavailable(int status)
    {
        using var microcks = new Answers((_, _) => new Answer(status, [], Encoding.UTF8.GetBytes("[]")));

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task An_empty_answer_names_no_API()
    {
        using var microcks = new Answers((_, _) => Json(string.Empty));

        Assert.Empty(await Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task What_follows_the_first_JSON_value_is_ignored()
    {
        using var microcks = new Answers((path, _) => Json(path.StartsWith("/api/services", StringComparison.Ordinal) ? "[{\"name\":\"Order API\",\"version\":\"1.0\",\"type\":\"REST\"}] <html>not json" : "[] }{"));

        Assert.Equal([ApiIdentity.Of("Order API", "1.0")], (await Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken)).Select(api => api.Api));
    }

    [Fact]
    public async Task A_document_nested_beyond_64_levels_is_read_as_Jackson_reads_it()
    {
        var deep = new string('[', 100) + new string(']', 100);
        using var microcks = new Answers((path, _) => Json(path.StartsWith("/api/services", StringComparison.Ordinal) ? "[{\"name\":\"Order API\",\"version\":\"1.0\",\"type\":\"REST\",\"extra\":" + deep + "}]" : "[]"));

        Assert.Single(await Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task A_document_nested_beyond_1000_levels_is_Microcks_unavailable()
    {
        var deep = "[" + new string('[', 1000) + new string(']', 1000) + "]";
        using var microcks = new Answers((_, _) => Json(deep));

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task A_text_that_is_not_JSON_is_Microcks_unavailable()
    {
        using var microcks = new Answers((_, _) => Json("<html>"));

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken).AsTask());
    }

    [Fact]
    public async Task A_name_with_a_lone_surrogate_is_listed_not_a_crash()
    {
        using var microcks = new Answers((path, _) => Json(path.StartsWith("/api/services", StringComparison.Ordinal) ? "[{\"name\":\"\\uD800\",\"version\":\"1.0\",\"type\":\"REST\",\"id\":\"\\uD800\"}]" : "[]"));

        var imported = await Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ApiIdentity.Of("\uD800", "1.0"), Assert.Single(imported).Api);
    }

    [Fact]
    public async Task A_body_with_a_malformed_byte_is_decoded_with_a_replacement_character()
    {
        byte[] body = [.. "[{\"name\":\"Caf"u8.ToArray(), 0xE9, .. "\",\"version\":\"1.0\",\"type\":\"REST\"}]"u8.ToArray()];
        using var microcks = new Answers((path, _) => path.StartsWith("/api/services", StringComparison.Ordinal) ? new Answer(200, [("Content-Type", "application/json")], body) : Json("[]"));

        Assert.Equal(ApiIdentity.Of("Caf\uFFFD", "1.0"), Assert.Single(await Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken)).Api);
    }

    [Fact]
    public async Task A_body_is_decoded_in_the_charset_of_its_content_type()
    {
        var body = Encoding.Latin1.GetBytes("[{\"name\":\"Caf\u00e9\",\"version\":\"1.0\",\"type\":\"REST\"}]");
        using var microcks = new Answers((path, _) => path.StartsWith("/api/services", StringComparison.Ordinal) ? new Answer(200, [("Content-Type", "application/json; charset=ISO-8859-1")], body) : Json("[]"));

        Assert.Equal(ApiIdentity.Of("Caf\u00e9", "1.0"), Assert.Single(await Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken)).Api);
    }

    [Fact]
    public async Task A_charset_Java_does_not_know_is_read_as_UTF_8()
    {
        var body = Encoding.UTF8.GetBytes("[{\"name\":\"Caf\u00e9\",\"version\":\"1.0\",\"type\":\"REST\"}]");
        using var microcks = new Answers((path, _) => path.StartsWith("/api/services", StringComparison.Ordinal) ? new Answer(200, [("Content-Type", "application/json; charset=nonsense-9")], body) : Json("[]"));

        Assert.Equal(ApiIdentity.Of("Caf\u00e9", "1.0"), Assert.Single(await Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken)).Api);
    }

    [Fact]
    public async Task An_object_where_an_array_is_expected_is_read_by_its_values()
    {
        using var microcks = new Answers((path, _) => Json(path.StartsWith("/api/services", StringComparison.Ordinal)
            ? "{\"first\":{\"name\":\"Order API\",\"version\":\"1.0\",\"type\":\"REST\",\"id\":\"1\"}}"
            : "{\"j\":{\"name\":\"Order importer\",\"repositoryUrl\":\"https://github.com/payments/order-api/raw/main/o.yaml\",\"active\":true,\"serviceRefs\":{\"r\":{\"name\":\"Order API\",\"version\":\"1.0\"}}}}"));

        var imported = Assert.Single(await Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken));

        Assert.Equal([new RepositoryName(Forge.GitHub, "payments/order-api")], imported.Repositories);
    }

    [Fact]
    public async Task A_job_flag_written_as_text_or_number_is_read_as_a_boolean()
    {
        using var microcks = new Answers((path, _) => Json(path.StartsWith("/api/services", StringComparison.Ordinal)
            ? "[{\"name\":\"Order API\",\"version\":\"1.0\",\"type\":\"REST\"}]"
            : "[{\"name\":\"i\",\"repositoryUrl\":\"https://github.com/payments/order-api/raw/main/o.yaml\",\"active\":1,\"mainArtifact\":\"true\",\"serviceRefs\":[{\"name\":\"Order API\",\"version\":\"1.0\"}]},"
              + "{\"name\":\"j\",\"repositoryUrl\":\"https://github.com/other/order-api/raw/main/o.yaml\",\"active\":\"TRUE\",\"serviceRefs\":[{\"name\":\"Order API\",\"version\":\"1.0\"}]}]"));

        var imported = Assert.Single(await Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken));

        // "TRUE" is not true: the importer j is switched off, so only the active i names the API.
        Assert.Equal([new RepositoryName(Forge.GitHub, "payments/order-api")], imported.Repositories);
    }

    [Theory]
    [InlineData("9223372036854775807")]
    [InlineData("4611686018427387904")]
    [InlineData("1e30")]
    [InlineData("\"99999999999999999999\"")]
    [InlineData("-9223372036854775808")]
    public async Task A_token_lifetime_never_overflows(string lifetime)
    {
        var tokens = 0;
        using var microcks = new Answers((path, _) =>
        {
            if (path == "/token")
            {
                tokens++;
                return Json("{\"access_token\":\"t\",\"expires_in\":" + lifetime + "}");
            }
            return Json("[]");
        });
        var reader = new MicrocksRestContracts(microcks.Uri, Timeout, new MicrocksServiceAccount(new Uri(microcks.Url + "token"), "reader", "secret"));

        await reader.ImportedApisAsync(TestContext.Current.CancellationToken);
        await reader.ImportedApisAsync(TestContext.Current.CancellationToken);

        // A lifetime beyond the clock never expires; a negative one is expired as soon as it is taken (four reads, a token each).
        Assert.Equal(lifetime.StartsWith('-') ? 4 : 1, tokens);
    }

    [Fact]
    public async Task The_token_is_requested_with_the_client_credentials_grant_and_sent_as_a_bearer()
    {
        using var microcks = new Answers((path, request) => path == "/token" ? Json("{\"access_token\":\"abc\",\"expires_in\":3600.0}") : Json("[]"));
        var reader = new MicrocksRestContracts(microcks.Uri, Timeout, new MicrocksServiceAccount(new Uri(microcks.Url + "token"), "reader", "secret"));

        await reader.ImportedApisAsync(TestContext.Current.CancellationToken);

        var token = microcks.Requests.First(request => request.Path == "/token");
        Assert.Equal("POST", token.Method);
        Assert.Equal("Basic " + Convert.ToBase64String("reader:secret"u8.ToArray()), token.Authorization);
        Assert.Equal("grant_type=client_credentials", token.Body);
        Assert.Equal("application/x-www-form-urlencoded", token.ContentType);
        Assert.All(microcks.Requests.Where(request => request.Path != "/token"), request => Assert.Equal("Bearer abc", request.Authorization));
        Assert.Equal(1, microcks.Requests.Count(request => request.Path == "/token"));
    }

    [Fact]
    public async Task The_id_of_a_service_is_percent_encoded_as_one_path_segment()
    {
        using var microcks = new Answers((path, _) => Json(path.StartsWith("/api/services", StringComparison.Ordinal)
            ? "[{\"name\":\"Order API\",\"version\":\"1.0\",\"type\":\"REST\",\"id\":\"a b~*c/\u00e9\"}]"
            : "[]"));

        await Assert.ThrowsAsync<ContractNotSupportedException>(() => Reader(microcks).ContractOfAsync(ApiIdentity.Of("Order API", "1.0"), TestContext.Current.CancellationToken).AsTask());

        Assert.Contains(microcks.Requests, request => request.RawUrl == "/api/resources/service/a%20b~%2Ac%2F%C3%A9");
    }

    // The import date of the catalogue (EP-001-S01, FR-102): Microcks' lastUpdate, else createdOn, in epoch milliseconds or ISO-8601.
    [Theory]
    [InlineData("{\"createdOn\":1764000000000,\"lastUpdate\":1796811120000}", "2026-12-09T10:12:00Z")]
    [InlineData("{\"lastUpdate\":\"2026-12-09T10:12:00.000+00:00\"}", "2026-12-09T10:12:00Z")]
    [InlineData("{\"createdOn\":1796811120000}", "2026-12-09T10:12:00Z")]
    [InlineData("{\"createdOn\":1796811120000,\"lastUpdate\":\"not a date\"}", "2026-12-09T10:12:00Z")]
    [InlineData("{\"lastUpdate\":-99999999999999999}", null)]
    [InlineData("{}", null)]
    public async Task The_import_date_is_the_last_update_of_the_service_else_its_creation(string metadata, string? importedAt)
    {
        using var microcks = new Answers((path, _) => Json(path.StartsWith("/api/services", StringComparison.Ordinal)
            ? "[{\"name\":\"Order API\",\"version\":\"1.0\",\"type\":\"REST\",\"metadata\":" + metadata + "}]"
            : "[]"));

        Assert.Equal(importedAt is null ? null : DateTimeOffset.Parse(importedAt, System.Globalization.CultureInfo.InvariantCulture), Assert.Single(await Reader(microcks).ImportedApisAsync(TestContext.Current.CancellationToken)).ImportedAt);
    }

    // The contract of an Events API (#1013): its AsyncAPI document, the main artifact first; none when Microcks holds none, or no such API.
    [Theory]
    [InlineData("EVENT", """[{"type":"ASYNC_API_SPEC","name":"extra","content":"b"},{"type":"ASYNC_API_SPEC","name":"main","content":"a","mainArtifact":true}]""", "main")]
    [InlineData("EVENT", """[{"type":"API_EXAMPLES","name":"examples","content":"b","mainArtifact":true},{"type":"ASYNC_API_SPEC","name":"only","content":"a"}]""", "only")]
    [InlineData("EVENT", """[{"type":"OPEN_API_SPEC","name":"calls","content":"a","mainArtifact":true}]""", null)]
    [InlineData("EVENT", "[]", null)]
    [InlineData("REST", """[{"type":"ASYNC_API_SPEC","name":"main","content":"a","mainArtifact":true}]""", null)]
    [InlineData(null, "[]", null)]
    public async Task The_contract_of_an_Events_API_is_its_AsyncAPI_document(string? type, string resources, string? expected)
    {
        using var microcks = new Answers((path, _) => path switch
        {
            "/api/resources/service/7" => Json(resources),
            _ when type is null => new Answer(404, [], []),
            _ => Json("{\"service\":{\"id\":\"7\",\"type\":\"" + type + "\"}}"),
        });
        var operations = new MicrocksRestEventOperations(new MicrocksReads(microcks.Uri, Timeout, MicrocksServiceAccount.Anonymous()));

        var contract = await operations.EventContractOfAsync(ApiIdentity.Of("Claims Events", "1.0"), TestContext.Current.CancellationToken);

        Assert.Equal(expected, contract?.Name);
        Assert.Equal(expected is null ? null : "a", contract?.Content);
    }

    // The contract the examples are generated from (E1.11): the one of the protocol of the API, the main artifact first.
    [Theory]
    [InlineData("EVENT", """[{"type":"ASYNC_API_SPEC","name":"extra","content":"b"},{"type":"ASYNC_API_SPEC","name":"main","content":"a","mainArtifact":true}]""", "main")]
    [InlineData("REST", """[{"type":"ASYNC_API_SPEC","name":"events","content":"b","mainArtifact":true},{"type":"OPEN_API_SPEC","name":"calls","content":"a"}]""", "calls")]
    [InlineData("GRAPHQL", """[{"type":"OPEN_API_SPEC","name":"calls","content":"b","mainArtifact":true},{"type":"GRAPHQL_SCHEMA","name":"schema","content":"a"}]""", "schema")]
    [InlineData("SOAP_HTTP", """[{"type":"OPEN_API_SPEC","name":"calls","content":"a","mainArtifact":true}]""", null)]
    public async Task The_contract_of_the_examples_is_the_one_of_the_protocol(string type, string resources, string? expected)
    {
        using var microcks = new Answers((path, _) => Json(path == "/api/resources/service/7" ? resources
            : path.StartsWith("/api/services", StringComparison.Ordinal) ? "[{\"id\":\"7\",\"name\":\"orders-events\",\"version\":\"1.0\",\"type\":\"" + type + "\"}]" : "[]"));

        var contract = await Reader(microcks).ExampleContractOfAsync(ApiIdentity.Of("orders-events", "1.0"), TestContext.Current.CancellationToken);

        Assert.Equal(expected, contract?.Name);
        Assert.Null(await Reader(microcks).ExampleContractOfAsync(ApiIdentity.Of("orders-events", "2.0"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_contract_of_a_gRPC_service_is_its_file_and_those_it_imports()
    {
        using var microcks = new Answers((path, _) => Json(path switch
        {
            "/api/resources/service/7" => """[{"type":"PROTOBUF_SCHEMA","name":"money","path":"money.proto","content":"b"},{"type":"PROTOBUF_DESCRIPTOR","name":"made","content":"c"},{"type":"PROTOBUF_SCHEMA","name":"refund","content":"a"}]""",
            _ when path.StartsWith("/api/services", StringComparison.Ordinal) => """[{"id":"7","name":"acme.RefundService","version":"v1","type":"GRPC"}]""",
            _ => "[]",
        }));

        var contract = await Reader(microcks).ExampleContractOfAsync(ApiIdentity.Of("acme.RefundService", "v1"), TestContext.Current.CancellationToken);

        Assert.Equal(new ContractDocument("acme.RefundService", new GrpcContractText("acme.RefundService", ["a", "b"]).Text()), contract);
    }

    [Fact]
    public async Task An_events_API_without_its_contract_is_refused()
    {
        using var microcks = new Answers((path, _) => Json(path.StartsWith("/api/services", StringComparison.Ordinal) ? "[{\"id\":\"7\",\"name\":\"orders-events\",\"version\":\"1.0\",\"type\":\"EVENT\"}]" : "[]"));

        await Assert.ThrowsAsync<ContractNotSupportedException>(() => Reader(microcks).ExampleContractOfAsync(ApiIdentity.Of("orders-events", "1.0"), TestContext.Current.CancellationToken).AsTask());
    }

    // The examples Foundry delivered are found again in Microcks, of REST or of events (E1.11), by operation and name.
    [Theory]
    [InlineData("EVENT", """{"type":"unidirEvent","eventMessage":{"name":"OrderCreated nominal"}}""", true)]
    [InlineData("REST", """{"type":"reqRespPair","request":{"name":"OrderCreated nominal"}}""", true)]
    [InlineData("EVENT", """{"type":"unidirEvent","eventMessage":{}}""", false)]
    [InlineData("SOAP_HTTP", """{"type":"reqRespPair","request":{"name":"OrderCreated nominal"}}""", false)]
    public async Task The_examples_delivered_are_found_again(string type, string held, bool found)
    {
        var service = "{\"id\":\"7\",\"name\":\"orders-events\",\"version\":\"1.0\",\"type\":\"" + type + "\"}";
        using var microcks = new Answers((path, _) => Json(path.StartsWith("/api/tests", StringComparison.Ordinal) ? "[]"
            : path.StartsWith("/api/services/", StringComparison.Ordinal) ? "{\"service\":" + service + ",\"messagesMap\":{\"SUBSCRIBE orders\":[" + held + "]}}" : "[" + service + "]"));
        var reader = new MicrocksRestExamples(microcks.Uri, Timeout, MicrocksServiceAccount.Anonymous());

        var examples = await reader.ExamplesOfAsync(ApiIdentity.Of("orders-events", "1.0"), TestContext.Current.CancellationToken);

        Assert.Equal(found, examples.Holds(new ReviewItemKey(new OperationKey("SUBSCRIBE orders"), new ItemName("OrderCreated nominal"))));
        Assert.Equal(type == "SOAP_HTTP" ? 0 : 1, (await reader.VersionsOfAsync(new ApiName("orders-events"), TestContext.Current.CancellationToken)).Count);
    }

    // Microcks files the examples and the tests of a GraphQL operation under the name of its field (E1.11): they read under its verb and
    // its name, as reviewed, under both verbs when a query and a mutation share it.
    [Fact]
    public async Task The_examples_of_a_GraphQL_API_are_found_again_with_their_test()
    {
        using var microcks = new Answers((path, _) => Json(path.StartsWith("/api/tests", StringComparison.Ordinal)
            ? """[{"testDate":1700000000000,"testCaseResults":[{"operationName":"film","testStepResults":[{"requestName":"film nominal","success":true}]}]}]"""
            : """{"service":{"id":"7","type":"GRAPHQL","operations":[{"name":"film","method":"QUERY"},{"name":"review","method":"QUERY"},{"name":"review","method":"MUTATION"},{"name":"watched","method":"SUBSCRIPTION"}]},"messagesMap":{"film":[{"request":{"name":"film nominal"}}],"review":[{"request":{"name":"review nominal"}}],"watched":[{"request":{"name":"watched nominal"}}]}}"""));

        var examples = await new MicrocksRestExamples(microcks.Uri, Timeout, MicrocksServiceAccount.Anonymous())
            .ExamplesOfAsync(ApiIdentity.Of("films-graph", "1.0.0"), TestContext.Current.CancellationToken);

        Assert.Equal(["QUERY film", "QUERY review", "MUTATION review", "watched"], examples.Imported.Select(example => example.Operation.Value));
        Assert.NotNull(examples.LastTestOf(new ReviewItemKey(new OperationKey("QUERY film"), new ItemName("film nominal"))));
    }

    [Fact]
    public async Task The_async_read_answers_the_object_and_none_on_404()
    {
        using var microcks = new Answers((path, _) => path == "/api/one" ? Json("{\"name\":\"Order API\"}") : new Answer(404, [], []));
        var reads = new MicrocksReads(microcks.Uri, Timeout, MicrocksServiceAccount.Anonymous());

        var one = await reads.GetAsync("/api/one", CancellationToken.None);
        var missing = await reads.GetOrNoneAsync("/api/missing", CancellationToken.None);

        Assert.Equal("Order API", one.Path("name").AsText());
        Assert.Null(missing);
    }

    [Fact]
    public async Task The_async_read_of_an_unavailable_Microcks_is_Microcks_unavailable()
    {
        using var microcks = new Answers((_, _) => new Answer(500, [], []));
        var reads = new MicrocksReads(microcks.Uri, Timeout, MicrocksServiceAccount.Anonymous());

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => reads.GetAsync("/api/one", CancellationToken.None));
    }

    [Fact]
    public async Task The_async_token_is_requested_with_the_client_credentials_grant_and_sent_as_a_bearer()
    {
        using var microcks = new Answers((path, _) => path == "/token" ? Json("{\"access_token\":\"abc\",\"expires_in\":3600.0}") : Json("{}"));
        var reads = new MicrocksReads(microcks.Uri, Timeout, new MicrocksServiceAccount(new Uri(microcks.Url + "token"), "reader", "secret"));

        await reads.GetAsync("/api/one", TestContext.Current.CancellationToken);

        var token = Assert.Single(microcks.Requests, request => request.Path == "/token");
        Assert.Equal("POST", token.Method);
        Assert.Equal("Basic " + Convert.ToBase64String("reader:secret"u8.ToArray()), token.Authorization);
        Assert.Equal("grant_type=client_credentials", token.Body);
        Assert.Equal("application/x-www-form-urlencoded", token.ContentType);
        Assert.Equal("Bearer abc", Assert.Single(microcks.Requests, request => request.Path == "/api/one").Authorization);
    }

    [Theory]
    [InlineData("9223372036854775807", 1)]
    [InlineData("4611686018427387904", 1)]
    [InlineData("1e30", 1)]
    [InlineData("\"99999999999999999999\"", 1)]
    [InlineData("-9223372036854775808", 2)]
    [InlineData("0", 2)]
    public async Task The_async_token_is_kept_while_it_lives_and_renewed_once_it_is_expired(string lifetime, int tokens)
    {
        using var microcks = new Answers((path, _) => path == "/token" ? Json("{\"access_token\":\"t\",\"expires_in\":" + lifetime + "}") : Json("{}"));
        var reads = new MicrocksReads(microcks.Uri, Timeout, new MicrocksServiceAccount(new Uri(microcks.Url + "token"), "reader", "secret"));

        await reads.GetAsync("/api/one", TestContext.Current.CancellationToken);
        await reads.GetAsync("/api/one", TestContext.Current.CancellationToken);

        Assert.Equal(tokens, microcks.Requests.Count(request => request.Path == "/token"));
    }

    [Theory]
    [InlineData(301)]
    [InlineData(302)]
    [InlineData(404)]
    [InlineData(500)]
    public async Task An_async_read_answering_outside_2xx_is_Microcks_unavailable(int status)
    {
        using var microcks = new Answers((_, _) => new Answer(status, [], []));
        var reads = new MicrocksReads(microcks.Uri, Timeout, MicrocksServiceAccount.Anonymous());

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => reads.GetAsync("/api/one", TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(301)]
    [InlineData(302)]
    [InlineData(500)]
    public async Task An_async_optional_read_answering_outside_2xx_except_404_is_Microcks_unavailable(int status)
    {
        using var microcks = new Answers((_, _) => new Answer(status, [], []));
        var reads = new MicrocksReads(microcks.Uri, Timeout, MicrocksServiceAccount.Anonymous());

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => reads.GetOrNoneAsync("/api/one", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task An_async_redirect_is_not_followed_even_for_a_read_that_may_find_nothing()
    {
        using var elsewhere = new Answers((_, _) => Json("{\"name\":\"Order API\"}"));
        using var microcks = new Answers((_, _) => new Answer(302, [("Location", elsewhere.Url + "api/one")], []));
        var reads = new MicrocksReads(microcks.Uri, Timeout, MicrocksServiceAccount.Anonymous());

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => reads.GetOrNoneAsync("/api/one", TestContext.Current.CancellationToken));
        Assert.Empty(elsewhere.Requests);
    }

    [Fact]
    public async Task An_async_token_request_refused_is_Microcks_unavailable_and_no_read_is_sent()
    {
        using var microcks = new Answers((path, _) => path == "/token" ? new Answer(401, [], []) : Json("{}"));
        var reads = new MicrocksReads(microcks.Uri, Timeout, new MicrocksServiceAccount(new Uri(microcks.Url + "token"), "reader", "wrong"));

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => reads.GetAsync("/api/one", TestContext.Current.CancellationToken));
        Assert.DoesNotContain(microcks.Requests, request => request.Path == "/api/one");
    }

    [Fact]
    public async Task An_async_read_of_a_Microcks_nobody_listens_to_is_Microcks_unavailable()
    {
        using var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        var reads = new MicrocksReads(new Uri("http://127.0.0.1:" + port + "/"), Timeout, MicrocksServiceAccount.Anonymous());

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => reads.GetAsync("/api/one", TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_Microcks_or_a_token_endpoint_that_takes_the_call_and_never_answers_is_Microcks_unavailable_once_the_timeout_passes(bool withToken)
    {
        using var silent = new SilentServer();
        var account = withToken ? new MicrocksServiceAccount(new Uri(silent.Uri, "token"), "reader", "secret") : MicrocksServiceAccount.Anonymous();
        var reads = new MicrocksReads(silent.Uri, SilentServer.Timeout, account);
        var started = Stopwatch.StartNew();

        await Assert.ThrowsAsync<MicrocksUnavailableException>(() => reads.GetAsync("/api/one", TestContext.Current.CancellationToken));

        Assert.InRange(started.Elapsed, SilentServer.Timeout / 2, SilentServer.Patience);
    }

    [Fact]
    public async Task A_read_survives_one_passing_failure_of_Microcks()
    {
        var asked = 0;
        using var microcks = new Answers((_, _) => Interlocked.Increment(ref asked) == 1 ? new Answer(503, [], []) : Json("[]"));
        var reads = new MicrocksReads(microcks.Uri, TimeSpan.FromSeconds(20), MicrocksServiceAccount.Anonymous());

        await reads.GetAsync("/api/services", TestContext.Current.CancellationToken);

        Assert.Equal(2, asked);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_cancelled_async_read_is_a_cancellation_and_not_Microcks_unavailable(bool withToken)
    {
        using var microcks = new Answers((_, _) => Json("{}"));
        var account = withToken ? new MicrocksServiceAccount(new Uri(microcks.Url + "token"), "reader", "secret") : MicrocksServiceAccount.Anonymous();
        var reads = new MicrocksReads(microcks.Uri, Timeout, account);
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => reads.GetAsync("/api/one", cancelled.Token));
    }

    private static MicrocksRestContracts Reader(Answers microcks) => new(microcks.Uri, Timeout, MicrocksServiceAccount.Anonymous());

    private static Answer Json(string body) => new(200, [("Content-Type", "application/json")], Encoding.UTF8.GetBytes(body));

    private sealed record Answer(int Status, (string Name, string Value)[] Headers, byte[] Body);

    private sealed record Seen(string Method, string Path, string RawUrl, string? Authorization, string? ContentType, string Body);

    /// <summary>A local HTTP server that answers each request as the test says.</summary>
    private sealed class Answers : IDisposable
    {
        private readonly HttpListener listener = new();
        private readonly Func<string, Seen, Answer> answer;
        private readonly List<Seen> requests = [];

        public Answers(Func<string, Seen, Answer> answer)
        {
            this.answer = answer;
            Url = Listen(listener);
            _ = Task.Run(Serve);
        }

        // A free port can be taken by a parallel test between the probe and the start: another one then.
        private static string Listen(HttpListener listener)
        {
            for (var attempt = 1; ; attempt++)
            {
                var url = $"http://127.0.0.1:{FreePort()}/";
                listener.Prefixes.Add(url);
                try
                {
                    listener.Start();
                    return url;
                }
                catch (HttpListenerException) when (attempt < 5)
                {
                    listener.Prefixes.Remove(url);
                }
            }
        }

        private static int FreePort()
        {
            using var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();
            return port;
        }

        public string Url { get; }

        public Uri Uri => new(Url);

        public IReadOnlyList<Seen> Requests
        {
            get
            {
                lock (requests)
                {
                    return [.. requests];
                }
            }
        }

        public void Dispose() => listener.Close();

        private async Task Serve()
        {
            while (listener.IsListening)
            {
                try
                {
                    var context = await listener.GetContextAsync();
                    Respond(context);
                }
                catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException)
                {
                    return;
                }
            }
        }

        private void Respond(HttpListenerContext context)
        {
            using var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
            var seen = new Seen(
                context.Request.HttpMethod, context.Request.Url!.AbsolutePath, context.Request.RawUrl!, context.Request.Headers["Authorization"], context.Request.ContentType, reader.ReadToEnd());
            lock (requests)
            {
                requests.Add(seen);
            }
            var reply = answer(seen.Path, seen);
            context.Response.StatusCode = reply.Status;
            foreach (var (name, value) in reply.Headers)
            {
                if (name == "Content-Type")
                {
                    context.Response.ContentType = value;
                }
                else
                {
                    context.Response.Headers[name] = value;
                }
            }
            context.Response.ContentLength64 = reply.Body.Length;
            context.Response.OutputStream.Write(reply.Body);
            context.Response.Close();
        }
    }
}
