using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Foundry.IntegrationTest.Containers;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// <c>POST /api/contracts</c> (E1.1, E1.11): an uploaded contract file, multipart field <c>contract</c>, shown as its API
/// name, version and operation keys; no file is a bad request, a file that is not UTF-8 text is unreadable, a contract that
/// is neither OpenAPI 3.x, AsyncAPI 2.x or 3.x nor a GraphQL schema nor the .proto file of a gRPC service is refused. Without Microcks configured, its imported APIs are unavailable while an uploaded contract
/// stays usable.
/// </summary>
public sealed class ContractApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    internal static readonly string[] OrderOperations =
        ["POST /orders", "GET /orders", "GET /orders/{id}", "PUT /orders/{id}", "DELETE /orders/{id}", "POST /orders/{id}/cancel"];

    [Fact]
    public async Task An_uploaded_contract_shows_its_API_its_version_and_its_operations()
    {
        var contract = await File.ReadAllBytesAsync(SharedInfrastructure.Simulation("reference/order-api-1.3-microcks/order-api-1.3.yaml"), TestContext.Current.CancellationToken);

        using var response = await Upload(contract, "order-api-1.3.yaml");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var view = await Body(response);
        Assert.Equal("Order API", view.GetProperty("apiName").GetString());
        Assert.Equal("1.3", view.GetProperty("apiVersion").GetString());
        Assert.False(view.GetProperty("events").GetBoolean());
        Assert.Equal(Sorted(OrderOperations), Sorted(view.GetProperty("operations").EnumerateArray().Select(operation => operation.GetString() ?? string.Empty)));
    }

    [Fact]
    public async Task A_request_without_contract_file_is_a_bad_request()
    {
        using var client = host.CreateClient();
        using var form = new MultipartFormDataContent { { new StringContent("Order API"), "name" } };
        using var request = Request(HttpMethod.Post, "/api/contracts", "payments-team");
        request.Content = form;

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var refusal = await Body(response);
        Assert.Equal("ContractFileMissing", refusal.GetProperty("reason").GetString());
        Assert.Equal("the request carries no contract file", refusal.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task A_contract_file_larger_than_10_MB_is_too_large()
    {
        using var response = await Upload(new byte[(10 * 1024 * 1024) + 1], "order-api.yaml");

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task A_contract_file_that_is_not_UTF8_text_is_unreadable()
    {
        using var response = await Upload([0x6f, 0x70, 0x65, 0x6e, 0xff, 0xfe, 0x00], "order-api.yaml");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("ContractNotReadable", (await Body(response)).GetProperty("reason").GetString());
    }

    [Theory]
    [InlineData("swagger: '2.0'\ninfo:\n  title: Orders\n  version: '1'\npaths: {}\n")]
    [InlineData("asyncapi: 1.2.0\ninfo:\n  title: Events\n  version: '1'\ntopics: {}\n")]
    public async Task A_contract_that_is_neither_OpenAPI_nor_a_recent_AsyncAPI_is_refused(string contract)
    {
        using var response = await Upload(Encoding.UTF8.GetBytes(contract), "contract.yaml");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("ContractNotSupported", (await Body(response)).GetProperty("reason").GetString());
    }

    [Fact]
    public async Task An_AsyncAPI_contract_without_channel_has_no_operation_to_give_examples()
    {
        using var response = await Upload(Encoding.UTF8.GetBytes("asyncapi: 2.6.0\ninfo:\n  title: Events\n  version: '1'\nchannels: {}\n"), "events.yaml");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("ContractWithoutOperation", (await Body(response)).GetProperty("reason").GetString());
    }

    // E1.11: the queries and the mutations of a GraphQL API get examples too, so its schema is shown, and said to be one.
    [Fact]
    public async Task A_GraphQL_schema_shows_its_operations_and_that_it_is_one()
    {
        using var response = await Upload(Encoding.UTF8.GetBytes("# microcksId: films-graph : 1.0.0\ntype Query { film(id: ID!): Int }\ntype Mutation { rate(stars: Int!): Int }\n"), "films-graph.graphql");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var view = await Body(response);
        Assert.Equal(("films-graph", "1.0.0", true, false),
            (view.GetProperty("apiName").GetString(), view.GetProperty("apiVersion").GetString(), view.GetProperty("graphQl").GetBoolean(), view.GetProperty("events").GetBoolean()));
        Assert.Equal(["QUERY film", "MUTATION rate"], view.GetProperty("operations").EnumerateArray().Select(operation => operation.GetString()));
    }

    [Fact]
    public async Task A_GraphQL_schema_that_does_not_name_its_api_is_refused_with_the_line_to_add()
    {
        using var response = await Upload(Encoding.UTF8.GetBytes("type Query { film(id: ID!): Int }"), "films-graph.graphql");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var refusal = await Body(response);
        Assert.Equal("GraphQlSchemaUnnamed", refusal.GetProperty("reason").GetString());
        Assert.Contains("# microcksId: name : version", refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    // Refused at the load, with its limit, rather than at the delivery.
    [Fact]
    public async Task A_GraphQL_schema_too_large_for_its_examples_to_be_checked_is_refused_with_the_limit()
    {
        var queries = string.Join(' ', Enumerable.Range(0, 11_000).Select(rank => "q" + rank + ": Int"));

        using var response = await Upload(Encoding.UTF8.GetBytes("# microcksId: films-graph : 1.0.0\ntype Query { " + queries + " }"), "films-graph.graphql");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var refusal = await Body(response);
        Assert.Equal("GraphQlSchemaTooLarge", refusal.GetProperty("reason").GetString());
        Assert.Contains("3145728", refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    // E1.11: the methods of a gRPC service get examples too, so its .proto file is shown, and said to be one.
    [Fact]
    public async Task A_proto_file_shows_the_methods_of_its_service_and_that_it_is_one()
    {
        var proto = "syntax = \"proto3\"; package acme.lab.v1; message Held { int32 rank = 1; } service Refunds { rpc Create (Held) returns (Held); rpc Watch (Held) returns (stream Held); }";

        using var response = await Upload(Encoding.UTF8.GetBytes(proto), "refunds.proto");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var view = await Body(response);
        Assert.Equal(("acme.lab.v1.Refunds", "v1", true, false),
            (view.GetProperty("apiName").GetString(), view.GetProperty("apiVersion").GetString(), view.GetProperty("grpc").GetBoolean(), view.GetProperty("graphQl").GetBoolean()));
        Assert.Equal(["Create", "Watch"], view.GetProperty("operations").EnumerateArray().Select(operation => operation.GetString()));
    }

    // Microcks answers 400 to such a file: refused at the load, rather than examples no mock would give.
    [Fact]
    public async Task A_proto_file_whose_syntax_Microcks_does_not_import_is_refused_with_the_line_to_write()
    {
        using var response = await Upload(Encoding.UTF8.GetBytes("syntax = \"proto2\"; package acme.v1; message Held { optional int32 rank = 1; } service Refunds { rpc Create (Held) returns (Held); }"), "refunds.proto");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var refusal = await Body(response);
        Assert.Equal("ProtoSyntaxNotImported", refusal.GetProperty("reason").GetString());
        Assert.Contains("syntax = \"proto3\"", refusal.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    // E1.11: the messages of an events API get examples too, so its contract is shown, and said to describe messages.
    [Fact]
    public async Task An_AsyncAPI_contract_shows_the_operations_of_its_channels_and_that_it_describes_messages()
    {
        var contract = "asyncapi: 2.6.0\ninfo: {title: orders-events, version: 1.0.0}\nchannels: {orders/created: {subscribe: {message: {name: OrderCreated, payload: {type: object}}}}}\n";

        using var response = await Upload(Encoding.UTF8.GetBytes(contract), "orders-events.yaml");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var view = await Body(response);
        Assert.Equal(("orders-events", "1.0.0", true), (view.GetProperty("apiName").GetString(), view.GetProperty("apiVersion").GetString(), view.GetProperty("events").GetBoolean()));
        Assert.Equal(["SUBSCRIBE orders/created"], view.GetProperty("operations").EnumerateArray().Select(operation => operation.GetString()));
    }

    [Fact]
    public async Task An_anonymous_caller_cannot_upload_a_contract()
    {
        using var response = await Upload(Encoding.UTF8.GetBytes("openapi: 3.0.3"), "order-api.yaml", groups: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Without_Microcks_its_imported_APIs_are_unavailable()
    {
        using var client = host.CreateClient();
        using var request = Request(HttpMethod.Get, "/api/microcks/apis/Order API/1.3", "payments-team");
        request.Headers.Add("Accept-Language", "fr");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var refusal = await Body(response);
        Assert.Equal("MicrocksUnavailable", refusal.GetProperty("reason").GetString());
        Assert.Equal("Microcks indisponible", refusal.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task A_multipart_body_without_boundary_is_a_bad_request_not_too_large()
    {
        using var client = host.CreateClient();
        using var request = Request(HttpMethod.Post, "/api/contracts", "payments-team");
        request.Content = new ByteArrayContent("openapi: 3.0.3"u8.ToArray());
        request.Content.Headers.TryAddWithoutValidation("Content-Type", "multipart/form-data");

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    internal static string[] Sorted(IEnumerable<string> operations) => [.. operations.Order(StringComparer.Ordinal)];

    internal static HttpRequestMessage Request(HttpMethod method, string path, string? groups)
    {
        var request = new HttpRequestMessage(method, path);
        if (groups is not null)
        {
            request.Headers.Add(TestIdentity.Header, groups);
        }

        return request;
    }

    /// <summary>What an answer tells of the first page of a list of as many rows (#1070).</summary>
    internal static string FirstPage(int total) => $$"""{"number":1,"size":30,"total":{{total}}}""";

    internal static async Task<JsonElement> Body(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

    private async Task<HttpResponseMessage> Upload(byte[] contract, string fileName, string? groups = "payments-team")
    {
        using var client = host.CreateClient();
        using var file = new ByteArrayContent(contract);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/yaml");
        using var form = new MultipartFormDataContent { { file, "contract", fileName } };
        using var request = Request(HttpMethod.Post, "/api/contracts", groups);
        request.Content = form;
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
