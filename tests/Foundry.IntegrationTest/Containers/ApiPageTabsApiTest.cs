using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using Foundry.Application.Catalogue.Published;
using Foundry.Domain.SharedKernel;
using Foundry.IntegrationTest.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.IntegrationTest.Containers;

/// <summary>
/// The page of an API by tabs (EP-001-S24, FR-102, FR-104) against the shared Microcks of the run: the walking skeleton,
/// through the .NET host, its projection at start, which lists acme-payments, and
/// <c>GET /api/portal/apis/{name}/operations</c> read by checkout-team, whose header names its protocol, its team and its
/// version; and the operations Microcks serves for the Events API orders-events, read from the real Microcks and listed on
/// its page.
/// </summary>
[Collection(SharedInfrastructure.MicrocksCollection)]
public sealed class ApiPageTabsApiTest(SharedInfrastructure infrastructure) : IClassFixture<StartedContainers>
{
    private const string Karim = "checkout-team";

    /// <summary>grpcurl with a shell, as the person who pastes the command has them.</summary>
    private const string GrpcurlImage = "fullstorydev/grpcurl:v1.9.3-alpine";

    /// <summary>The GitHub the host reads: the reserved host <c>github.invalid</c>, which never resolves, as Microcks never fetches it.</summary>
    private const string GitHub = "http://github.invalid";
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);
    private static readonly DateTimeOffset Pass = new(2026, 12, 9, 10, 40, 0, TimeSpan.Zero);

    // Walking skeleton of S1_Karim lit l'en-tête d'acme-payments : son nom, son protocole, son équipe et sa version
    [Fact]
    public async Task S1_Walking_skeleton_Karim_reads_the_header_of_acme_payments_its_name_its_protocol_its_team_and_its_version()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-operations/acme-payments-2.3.0.yaml"), "acme-payments-2.3.0.yaml");
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/acme-payments-2.3.0.yaml", "acme-payments", "2.3.0", cancellation: token);
        using var host = new ApiPageHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();

        var (status, page) = await OnceListed(client, "acme-payments", token);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(
            ("acme-payments", "REST", "2.3.0"),
            (page.GetProperty("name").GetString(), page.GetProperty("protocol").GetString(), page.GetProperty("version").GetString()));
        Assert.Equal(["payments-team"], page.GetProperty("owner").GetProperty("teams").EnumerateArray().Select(team => team.GetString()));
    }

    // AC-04 against the real Microcks: the operations it serves for an Events API are listed on its page, by their direction then their channel.
    [Fact]
    public async Task The_page_of_an_Events_API_lists_the_operations_the_real_Microcks_serves_for_it()
    {
        var token = TestContext.Current.CancellationToken;
        infrastructure.Microcks.ImportAsMainArtifact(SharedInfrastructure.Simulation("reference/api-catalogue/orders-events-1.2.0.yaml"));
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/logistics-contracts/contents/orders-events-1.2.0.yaml", "orders-events", "1.2.0", cancellation: token);
        using var host = new ApiPageHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();

        var (status, page) = await OnceListed(client, "orders-events", token);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("EVENT", page.GetProperty("protocol").GetString());
        Assert.Equal(["SUBSCRIBE orders/created"], page.GetProperty("operations").EnumerateArray().Select(operation => operation.GetProperty("key").GetString()));
        // Beside them, the text of its AsyncAPI contract, which is scored (#1013).
        var kept = await host.Services.GetRequiredService<IKeptContracts>().ContractOfAsync(ApiIdentity.Of("orders-events", "1.2.0"), token);
        Assert.StartsWith("asyncapi: 2.6.0", kept, StringComparison.Ordinal);
        // Its channel, by the name Microcks gives the operation, and its AsyncAPI document as a file.
        var (read, channel) = await Read(client, "/api/portal/apis/orders-events/channels?operation=SUBSCRIBE%20orders%2Fcreated", token);
        Assert.Equal((HttpStatusCode.OK, "read"), (read, channel.GetProperty("reading").GetString()));
        Assert.Equal(("sends", "orders/created"), (channel.GetProperty("channel").GetProperty("direction").GetString(), channel.GetProperty("channel").GetProperty("address").GetString()));
        Assert.Equal(["OrderCreated"], channel.GetProperty("channel").GetProperty("messages").EnumerateArray().Select(message => message.GetProperty("name").GetString()));
        // A channel is asked for by the name of its operation: without one, none is found.
        var (unnamed, _) = await Read(client, "/api/portal/apis/orders-events/channels", token);
        Assert.Equal(HttpStatusCode.NotFound, unnamed);
        // Its mock: this Microcks has no component that sends messages, so that no address is given, and its operation opens in its console.
        var mock = channel.GetProperty("mock");
        Assert.Equal(("noComponent", 0), (mock.GetProperty("standing").GetString(), mock.GetProperty("targets").GetArrayLength()));
        Assert.EndsWith("/#/services/orders-events:1.2.0?operation=SUBSCRIBE%20orders%2Fcreated", channel.GetProperty("microcksUrl").GetString(), StringComparison.Ordinal);
        Assert.True(page.GetProperty("downloadable").GetBoolean());
        using var download = await client.SendAsync(ContractApiTest.Request(HttpMethod.Get, "/api/portal/apis/orders-events/contract", Karim), token);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal(kept, await download.Content.ReadAsStringAsync(token));
        // The same channel for the agent of Karim: found by its message, then read in Markdown at the address the tool get_operation calls.
        var (_, found) = await Read(client, "/api/portal/search?q=OrderCreated", token);
        Assert.Contains("SUBSCRIBE orders/created", found.GetProperty("results").EnumerateArray().Where(result => result.GetProperty("api").GetString() == "orders-events").Select(result => result.GetProperty("operation").GetString()));
        const string InTheQuery = "/api/portal/apis/orders-events/context.md?operation=SUBSCRIBE%20orders%2Fcreated";
        var context = await Markdown(client, InTheQuery, token);
        Assert.All(["The API sends the messages.", "OrderCreated", "Microcks does not send these messages"], text => Assert.Contains(text, context, StringComparison.Ordinal));
        Assert.Contains("(" + InTheQuery + ")", await Markdown(client, "/api/portal/apis/orders-events/context.md", token), StringComparison.Ordinal);
        using var anonymous = await client.GetAsync(InTheQuery, token);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    // FR-101, FR-103, FR-105 against the real Microcks: a GraphQL API is read from the schema it holds, and its mock answers the call to copy.
    [Fact]
    public async Task The_call_to_copy_of_a_GraphQL_API_is_answered_by_the_mock_of_the_real_Microcks()
    {
        var token = TestContext.Current.CancellationToken;
        var schema = SharedInfrastructure.Simulation("reference/api-catalogue/films-graph-1.0.0.graphql");
        infrastructure.Microcks.ImportAsMainArtifact(schema);
        infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/api-catalogue/films-graph-1.0.0.examples.yaml"));
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/films-graph-1.0.0.graphql", "films-graph", "1.0.0", cancellation: token);
        using var host = new ApiPageHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'));
        using var client = host.CreateClient();

        var (status, page) = await OnceListed(client, "films-graph", token);

        Assert.Equal((HttpStatusCode.OK, "GRAPHQL", true), (status, page.GetProperty("protocol").GetString(), page.GetProperty("downloadable").GetBoolean()));
        Assert.EndsWith("/graphql/films-graph/1.0.0", page.GetProperty("mockUrl").GetString(), StringComparison.Ordinal);
        var (_, listed) = await Read(client, "/api/portal/apis/films-graph/graphql", token);
        Assert.Equal(
            ["MUTATION addReview", "QUERY film", "QUERY search"],
            listed.GetProperty("operations").EnumerateArray().Select(operation => operation.GetProperty("operation").GetString()).Order(StringComparer.Ordinal));
        Assert.Equal(["reviewAdded"], listed.GetProperty("subscriptions").EnumerateArray().Select(name => name.GetString()));

        var (read, film) = await Read(client, "/api/portal/apis/films-graph/graphql/operation?operation=QUERY%20film", token);
        Assert.Equal((HttpStatusCode.OK, "read"), (read, film.GetProperty("reading").GetString()));
        Assert.EndsWith("/#/services/films-graph:1.0.0?operation=film", film.GetProperty("microcksUrl").GetString(), StringComparison.Ordinal);
        var call = film.GetProperty("detail").GetProperty("call");
        const string Answer = """{"data":{"film":{"id":"1","title":"Le Voyage","director":{"id":"2","name":"Ada"}}}}""";
        Assert.True(JsonElement.DeepEquals(JsonDocument.Parse(Answer).RootElement, await AnswerOf(page, call, token)));
        Assert.True(JsonElement.DeepEquals(JsonDocument.Parse(Answer).RootElement, await ShellAnswerOf(call, token)));

        // Its example, as the mock answers it, and an operation without any, whose call has no command.
        var mock = film.GetProperty("mock");
        var example = Assert.Single(mock.GetProperty("examples").EnumerateArray());
        Assert.Equal(
            ("arguments", "un film", "itself", false),
            (mock.GetProperty("dispatch").GetString(), example.GetProperty("name").GetString(), example.GetProperty("answered").GetString(), example.GetProperty("reviewed").GetBoolean()));
        Assert.True(JsonElement.DeepEquals(JsonDocument.Parse("""{"data":{"film":{"id":"1","title":"Le Voyage"}}}""").RootElement, await ShellAnswerOf(example, token)));
        var (_, review) = await Read(client, "/api/portal/apis/films-graph/graphql/operation?operation=MUTATION%20addReview", token);
        Assert.Equal(0, review.GetProperty("mock").GetProperty("examples").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, review.GetProperty("detail").GetProperty("call").GetProperty("curl").ValueKind);

        // A union: the fields of each of its types, asked by named fragments.
        var (_, search) = await Read(client, "/api/portal/apis/films-graph/graphql/operation?operation=QUERY%20search", token);
        Assert.Equal(["Film", "Director"], search.GetProperty("detail").GetProperty("types").GetProperty("choices").EnumerateArray().Select(type => type.GetProperty("name").GetString()));
        var found = await AnswerOf(page, search.GetProperty("detail").GetProperty("call"), token);
        Assert.Equal(["Le Voyage", "Ada"], found.GetProperty("data").GetProperty("search").EnumerateArray().Select(one => (one.TryGetProperty("title", out var title) ? title : one.GetProperty("name")).GetString()));

        using var download = await client.SendAsync(ContractApiTest.Request(HttpMethod.Get, "/api/portal/apis/films-graph/contract", Karim), token);
        Assert.Equal(("application/graphql", "films-graph-1.0.0.graphql"), (download.Content.Headers.ContentType?.MediaType, download.Content.Headers.ContentDisposition?.FileName?.Trim('"')));
        Assert.Equal(await File.ReadAllTextAsync(schema, token), await download.Content.ReadAsStringAsync(token));
        var context = await Markdown(client, "/api/portal/apis/films-graph/operations/QUERY%20film/context.md", token);
        Assert.All(
            ["(/api/portal/apis/films-graph/contract)", "\n" + page.GetProperty("mockUrl").GetString() + "\n", "id · String · ", "director.name · String · ", "\nun film\n", "\n" + call.GetProperty("curl").GetString() + "\n"],
            told => Assert.Contains(told, context, StringComparison.Ordinal));
        Assert.Equal(context, await Markdown(client, "/api/portal/apis/films-graph/context.md?operation=QUERY%20film", token));

        // The agent of Karim finds them by a field, then reads the queries and the mutations of the API with their addresses.
        var (_, byField) = await Read(client, "/api/portal/search?q=director%20name", token);
        Assert.Contains(("films-graph", "QUERY film", "director.name"), byField.GetProperty("results").EnumerateArray()
            .Select(result => (result.GetProperty("api").GetString(), result.GetProperty("operation").GetString(), result.GetProperty("field").GetString())));
        var api = await Markdown(client, "/api/portal/apis/films-graph/context.md", token);
        Assert.All(
            ["Un film, par son identifiant", "(/api/portal/apis/films-graph/operations/QUERY%20film/context.md)", "(/api/portal/apis/films-graph/operations/MUTATION%20addReview/context.md)", "\nreviewAdded\n"],
            told => Assert.Contains(told, api, StringComparison.Ordinal));
    }

    // FR-101, FR-103, FR-105 against the real Microcks: a gRPC service is read from the contract it holds, and grpcurl runs the command to copy.
    [Fact]
    public async Task The_command_to_copy_of_a_gRPC_method_is_answered_by_the_mock_of_the_real_Microcks()
    {
        const string Service = "acme.payments.v1.RefundService";
        var token = TestContext.Current.CancellationToken;
        var proto = SharedInfrastructure.Simulation("reference/api-catalogue/refund-service-v1.proto");
        infrastructure.Microcks.ImportAsMainArtifact(proto);
        infrastructure.Microcks.ImportAsSecondaryArtifact(SharedInfrastructure.Simulation("reference/api-catalogue/refund-service-v1.examples.yaml"));
        await new MicrocksImporters(infrastructure.Microcks.GetHttpEndpoint())
            .DeclareAsync(GitHub + "/repos/acme/payments-contracts/contents/refund-service-v1.proto", Service, "v1", cancellation: token);
        // The address of the mock as the container of grpcurl reaches it: the administrator gives it, for Microcks does not tell it.
        var address = infrastructure.Microcks.IpAddress + ":9090";
        using var host = new ApiPageHost(infrastructure.Microcks.GetHttpEndpoint().ToString().TrimEnd('/'), "http://" + address);
        using var client = host.CreateClient();

        var (status, page) = await OnceListed(client, Service, token);

        Assert.Equal((HttpStatusCode.OK, "GRPC", true, JsonValueKind.Null),
            (status, page.GetProperty("protocol").GetString(), page.GetProperty("downloadable").GetBoolean(), page.GetProperty("mockUrl").ValueKind));
        var (_, listed) = await Read(client, $"/api/portal/apis/{Service}/grpc", token);
        Assert.Equal("Refunds the payments of a client", listed.GetProperty("description").GetString());
        Assert.Equal(
            ["CreateRefund False False", "SendReceipts True False", "WatchRefunds False True"],
            listed.GetProperty("methods").EnumerateArray().Select(method => method.GetProperty("method").GetString() + " " + method.GetProperty("streams").GetProperty("sent").GetBoolean() + " " + method.GetProperty("streams").GetProperty("received").GetBoolean()).Order(StringComparer.Ordinal));

        var create = await MethodOf(client, Service, "CreateRefund", token);
        Assert.Equal("whole", create.GetProperty("mock").GetString());
        var fields = create.GetProperty("sent").GetProperty("messages")[0].GetProperty("fields").EnumerateArray().Select(field => field.GetProperty("number").GetInt32() + " " + field.GetProperty("name").GetString() + " " + field.GetProperty("type").GetString() + " " + field.GetProperty("label").GetString());
        Assert.Equal(["1 payment_id string singular", "2 amount Money singular", "3 reasons string repeated", "5 labels string map", "6 note string optional", "7 card Card oneOf", "8 iban string oneOf"], fields);
        var refunded = await PrintedBy(create, token);
        Assert.Equal(("REF-1", "STATUS_DONE"), (refunded.GetProperty("refundId").GetString(), refunded.GetProperty("status").GetString()));

        // The mock gives a single message of a stream, whatever the examples it holds, and takes a single one: what the page says of each.
        var watch = await MethodOf(client, Service, "WatchRefunds", token);
        Assert.Equal("oneReceived", watch.GetProperty("mock").GetString());
        Assert.StartsWith("REF-", (await PrintedBy(watch, token)).GetProperty("refundId").GetString(), StringComparison.Ordinal);
        var send = await MethodOf(client, Service, "SendReceipts", token);
        Assert.Equal("oneSent", send.GetProperty("mock").GetString());
        Assert.Equal("REF-1", (await PrintedBy(send, token)).GetProperty("refundId").GetString());

        // Its examples: the command of the one the mock answers with prints it, and the other is told without a command.
        var (_, watched) = await Read(client, $"/api/portal/apis/{Service}/grpc/method?method=WatchRefunds", token);
        Assert.Equal((address, false), (watched.GetProperty("mockAddress").GetProperty("address").GetString(), watched.GetProperty("mockAddress").GetProperty("tls").GetBoolean()));
        var mock = watched.GetProperty("mock");
        Assert.Equal(("same", 0, 0), (mock.GetProperty("dispatch").GetString(), mock.GetProperty("compared").GetArrayLength(), mock.GetProperty("leftOut").GetInt32()));
        var examples = mock.GetProperty("examples").EnumerateArray().ToList();
        Assert.Equal([("a refund done", "itself", null), ("a refund pending", "another", "a refund done")],
            examples.Select(example => (example.GetProperty("name").GetString(), example.GetProperty("answered").GetString(), example.GetProperty("given").GetString())));
        Assert.Equal((JsonValueKind.Null, false), (examples[1].GetProperty("command").ValueKind, examples[1].GetProperty("reviewed").GetBoolean()));
        Assert.Equal("REF-1", (await PrintedByCommand(examples[0], token)).GetProperty("refundId").GetString());

        using var download = await client.SendAsync(ContractApiTest.Request(HttpMethod.Get, $"/api/portal/apis/{Service}/contract", Karim), token);
        Assert.Equal(("text/plain", "acme.payments.v1.RefundService-v1.proto"), (download.Content.Headers.ContentType?.MediaType, download.Content.Headers.ContentDisposition?.FileName?.Trim('"')));
        Assert.Equal(await File.ReadAllTextAsync(proto, token), await download.Content.ReadAsStringAsync(token));

        // What an agent reads is the page, in Markdown: at its address, and at the one the tool get_operation asks.
        var context = await Markdown(client, $"/api/portal/apis/{Service}/operations/CreateRefund/context.md", token);
        Assert.All(
            [$"(/api/portal/apis/{Service}/contract)", "\n" + address + "\n", "payment_id · number 1 · string · ", "card · number 7 · Card · ", "\nSTATUS_DONE · number ", "\n" + create.GetProperty("call").GetProperty("command").GetString() + "\n"],
            told => Assert.Contains(told, context, StringComparison.Ordinal));
        Assert.Equal(context, await Markdown(client, $"/api/portal/apis/{Service}/context.md?operation=CreateRefund", token));

        // The agent of Karim finds it by a field, then reads the methods of the service with their addresses.
        var (_, byField) = await Read(client, "/api/portal/search?q=payment%20id", token);
        Assert.Contains((Service, "CreateRefund", "payment_id"), byField.GetProperty("results").EnumerateArray()
            .Select(result => (result.GetProperty("api").GetString(), result.GetProperty("operation").GetString(), result.GetProperty("field").GetString())));
        var service = await Markdown(client, $"/api/portal/apis/{Service}/context.md", token);
        Assert.All(
            ["Refunds the payments of a client", $"(/api/portal/apis/{Service}/operations/CreateRefund/context.md)", $"(/api/portal/apis/{Service}/operations/WatchRefunds/context.md)"],
            told => Assert.Contains(told, service, StringComparison.Ordinal));
    }

    private static async Task<JsonElement> MethodOf(HttpClient client, string service, string method, CancellationToken token)
    {
        var (status, page) = await Read(client, $"/api/portal/apis/{service}/grpc/method?method={method}", token);
        Assert.Equal((HttpStatusCode.OK, "read"), (status, page.GetProperty("reading").GetString()));
        return page.GetProperty("detail");
    }

    /// <summary>The one message the command of the call of this method prints.</summary>
    private static Task<JsonElement> PrintedBy(JsonElement method, CancellationToken token) => PrintedByCommand(method.GetProperty("call"), token);

    /// <summary>The one message the command of a call prints, run by a shell as a person pastes it.</summary>
    private static async Task<JsonElement> PrintedByCommand(JsonElement call, CancellationToken token)
    {
        await using var shell = new ContainerBuilder(GrpcurlImage)
            .WithEntrypoint("/bin/sh", "-c", "sleep 300")
            .Build();
        await shell.StartAsync(token);
        var ran = await shell.ExecAsync(["/bin/sh", "-c", call.GetProperty("command").GetString()!], token);
        Assert.True(ran.ExitCode == 0, ran.Stderr);
        return JsonDocument.Parse(ran.Stdout).RootElement;
    }

    /// <summary>What the mock answers to the query and the variables of this call.</summary>
    private static async Task<JsonElement> AnswerOf(JsonElement page, JsonElement call, CancellationToken token)
    {
        using var client = new HttpClient();
        using var response = await client.PostAsJsonAsync(
            page.GetProperty("mockUrl").GetString(), new { query = call.GetProperty("query").GetString(), variables = JsonDocument.Parse(call.GetProperty("variables").GetString()!).RootElement }, token);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ContractApiTest.Body(response);
    }

    /// <summary>What the command of this call prints, run as a person pastes it.</summary>
    private static async Task<JsonElement> ShellAnswerOf(JsonElement call, CancellationToken token)
    {
        var start = new ProcessStartInfo("/bin/sh") { RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add("-c");
        start.ArgumentList.Add(call.GetProperty("curl").GetString()!);
        using var shell = Process.Start(start)!;
        var progress = shell.StandardError.ReadToEndAsync(token);
        var printed = await shell.StandardOutput.ReadToEndAsync(token);
        await progress;
        await shell.WaitForExitAsync(token);
        return JsonDocument.Parse(printed).RootElement;
    }

    private static async Task<string> Markdown(HttpClient client, string address, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, Karim);
        using var response = await client.SendAsync(request, token);
        Assert.Equal((HttpStatusCode.OK, "text/markdown"), (response.StatusCode, response.Content.Headers.ContentType?.MediaType));
        return await response.Content.ReadAsStringAsync(token);
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> Read(HttpClient client, string address, CancellationToken token)
    {
        using var request = ContractApiTest.Request(HttpMethod.Get, address, Karim);
        using var response = await client.SendAsync(request, token);
        return (response.StatusCode, await ContractApiTest.Body(response));
    }

    /// <summary>
    /// The page of the API once the projection at start listed its operations, or as it last answered when the patience of
    /// the test runs out.
    /// </summary>
    private static async Task<(HttpStatusCode Status, JsonElement Body)> OnceListed(HttpClient client, string api, CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow + Patience;
        (HttpStatusCode Status, JsonElement Body) answer = default;
        while (DateTimeOffset.UtcNow <= deadline)
        {
            using var request = ContractApiTest.Request(HttpMethod.Get, "/api/portal/apis/" + api + "/operations", Karim);
            using var response = await client.SendAsync(request, token);
            answer = (response.StatusCode, await ContractApiTest.Body(response));
            if (answer.Status == HttpStatusCode.OK && answer.Body.GetProperty("operations").GetArrayLength() > 0)
            {
                return answer;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), token);
        }

        return answer;
    }

    /// <summary>
    /// The host reading the shared Microcks anonymously, the repository of acme-payments bound to payments-team and the one
    /// of orders-events to logistics-team, its clock fixed at the pass of 2026-12-09 at 10:40.
    /// </summary>
    private sealed class ApiPageHost(string url, string grpc = "") : FoundryHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(new FixedTime(Pass))));
        }

        protected override IReadOnlyDictionary<string, string> Settings => new Dictionary<string, string>
        {
            ["foundry.microcks.url"] = url,
            ["foundry.microcks.grpc-url"] = grpc,
            ["foundry.microcks.timeout"] = "5s",
            ["foundry.github.url"] = GitHub,
            ["foundry.github.team-bindings"] = "payments-team=acme/payments-contracts,logistics-team=acme/logistics-contracts",
        };
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
