using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using Foundry.Api.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// What a caller reads when the API cannot read what they sent: a problem that says why, and names the field when there is one,
/// in production as anywhere else, rather than a status alone.
/// </summary>
public sealed class UnreadableRequestTest(UnreadableRequestTest.InProduction host) : IClassFixture<UnreadableRequestTest.InProduction>
{
    private const string Visibility = "/api/portal/apis/acme-payments/visibility";

    [Theory]
    [InlineData("PUT", Visibility, """{"visibility":12}""", "visibility")]
    [InlineData("PUT", Visibility, """{"visibility":""", "visibility")]
    [InlineData("PUT", Visibility, """{"$visibility":tru}""", "$visibility")]
    [InlineData("PUT", Visibility, "[]", "body")]
    [InlineData("PUT", Visibility, "nothing", "body")]
    [InlineData("POST", "/api/portal/apis/acme-payments/operations/one/examples/one/try", """{"query":[{"name":12}]}""", "query[0].name")]
    public async Task A_body_that_does_not_read_names_the_field_it_stops_at(string method, string route, string body, string field)
    {
        using var answer = await SendAsync(method, route, new StringContent(body, Encoding.UTF8, "application/json"));

        await answer.AssertMalformedAsync(field);
    }

    [Fact]
    public async Task A_form_that_does_not_read_is_a_malformed_body()
    {
        var form = new StringContent("no boundary");
        form.Headers.ContentType = MediaTypeHeaderValue.Parse("multipart/form-data");

        using var answer = await SendAsync("POST", "/api/proposals", form);

        await answer.AssertMalformedAsync("body");
    }

    [Theory]
    [InlineData("PUT", Visibility)]
    [InlineData("POST", "/api/contracts")]
    public async Task A_type_of_content_the_operation_does_not_read_is_said(string method, string route)
    {
        using var answer = await SendAsync(method, route, new StringContent("nothing", Encoding.UTF8, "text/plain"));

        await answer.AssertRefusedAsync(HttpStatusCode.UnsupportedMediaType, "UnsupportedMediaType");
    }

    [Fact]
    public async Task A_form_asked_and_not_sent_is_another_type_of_content()
    {
        using var answer = await SendAsync("POST", "/api/proposals", null);

        await answer.AssertRefusedAsync(HttpStatusCode.UnsupportedMediaType, "UnsupportedMediaType");
    }

    [Fact]
    public async Task A_body_past_what_the_operation_reads_is_said()
    {
        var form = new MultipartFormDataContent { { new ByteArrayContent(new byte[(10 * 1024 * 1024) + 1]), "contract", "long.yaml" } };

        using var answer = await SendAsync("POST", "/api/contracts", form);

        await answer.AssertRefusedAsync(HttpStatusCode.RequestEntityTooLarge, "RequestTooLarge");
    }

    [Theory]
    [InlineData("events")]
    [InlineData("graphql")]
    public async Task A_kind_of_API_asked_with_no_yes_nor_no_names_its_parameter(string kind)
    {
        using var answer = await SendAsync("GET", $"/api/microcks/apis?{kind}=perhaps", null);

        await answer.AssertMalformedAsync(kind);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("false", false)]
    [InlineData("true", true)]
    public void A_kind_of_API_is_listed_when_it_is_asked_with_a_yes(string? asked, bool listed) =>
        Assert.Equal(listed, MalformedRequestException.Flag(asked, "events"));

    // What the server itself gives up reading: the host in memory holds no body to a size nor to a pace
    [Theory]
    [InlineData("application/json", 31_000_000, "RequestTooLarge", "413 Payload Too Large")]
    [InlineData("application/json", 100, "RequestTooSlow", "408 Request Timeout")]
    [InlineData("multipart/form-data; boundary=one", 100, "RequestTooSlow", "408 Request Timeout", "POST", "/api/proposals")]
    public async Task A_body_the_server_gives_up_reading_is_said(string type, int announced, string reason, string status, string method = "PUT", string route = Visibility)
    {
        await using var listening = new InProduction();
        listening.UseKestrel();
        using var client = listening.CreateClient();
        using var socket = new TcpClient(client.BaseAddress!.Host, client.BaseAddress.Port);
        await using var stream = socket.GetStream();
        var asked = $"{method} {route} HTTP/1.1\r\nHost: localhost\r\n{TestIdentity.Header}: checkout-team\r\nContent-Type: {type}\r\nContent-Length: {announced}\r\nConnection: close\r\n\r\n{{";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(asked), TestContext.Current.CancellationToken);
        using var reader = new StreamReader(stream);

        var answer = await reader.ReadToEndAsync(TestContext.Current.CancellationToken);

        Assert.StartsWith("HTTP/1.1 " + status, answer, StringComparison.Ordinal);
        Assert.Contains($"\"reason\":\"{reason}\"", answer, StringComparison.Ordinal);
    }

    // Two values for one field: a check may read one, and the change the other.
    [Theory]
    [InlineData("PUT", Visibility, """{"visibility":"internal","visibility":"public"}""", "visibility")]
    [InlineData("PUT", Visibility, """{"visibility":"internal","Visibility":"public"}""", "Visibility")]
    [InlineData("POST", "/api/portal/apis/acme-payments/operations/one/examples/one/try", """{"query":[{"name":"a","name":"b"}]}""", "query[0].name")]
    public async Task A_field_given_twice_is_refused(string method, string route, string body, string field)
    {
        using var answer = await SendAsync(method, route, new StringContent(body, Encoding.UTF8, "application/json"));

        await answer.AssertMalformedAsync(field);
    }

    [Theory]
    [InlineData("/api/proposals", "regenerateAi", "maybe")]
    [InlineData("/api/proposals", "regenerateAi", "true,true")]
    [InlineData("/api/proposals/microcks", "regenerateAi", "maybe")]
    [InlineData("/api/proposals/repository", "regenerateAi", "maybe")]
    [InlineData("/api/workflows/traffic", "traceFallback", "maybe")]
    [InlineData("/api/workflows/traffic/file", "traceFallback", "maybe")]
    public async Task A_choice_of_a_form_that_is_neither_true_nor_false_is_refused(string route, string choice, string asked)
    {
        using var form = new MultipartFormDataContent
        {
            { new StringContent("openapi: 3.0.3\ninfo: {title: one, version: '1'}\npaths: {}\n"), "contract", "one.yaml" },
            { new StringContent(asked), choice },
            { new StringContent("payments"), "name" },
            { new StringContent("1.0"), "version" },
            { new StringContent("github"), "forge" },
            { new StringContent("payments/order-api"), "repository" },
            { new StringContent("main"), "branch" },
            { new StringContent("openapi/order-api.yaml"), "path" },
            { new StringContent("one"), "workflow" },
            { new StringContent("one"), "previewed" },
        };

        using var answer = await SendAsync("POST", route, form);

        await answer.AssertMalformedAsync(choice);
    }

    [Theory]
    [InlineData("repository")]
    [InlineData("branch")]
    [InlineData("path")]
    public async Task A_generation_from_a_repository_names_the_part_of_the_location_left_out(string missing)
    {
        using var form = new MultipartFormDataContent();
        foreach (var (name, value) in new[] { ("repository", "payments/order-api"), ("branch", "main"), ("path", "openapi.yaml") }.Where(part => part.Item1 != missing))
        {
            form.Add(new StringContent(value), name);
        }

        using var answer = await SendAsync("POST", "/api/proposals/repository", form);

        await answer.AssertMalformedAsync(missing);
    }

    [Fact]
    public async Task An_answer_does_not_tell_what_serves_it()
    {
        await using var listening = new InProduction();
        listening.UseKestrel();
        using var client = listening.CreateClient();

        using var answer = await client.GetAsync(new Uri("/api/my-team-spaces", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Empty(answer.Headers.Server);
    }

    [Fact]
    public async Task An_edited_value_without_its_item_names_what_is_missing()
    {
        using var answer = await SendAsync("POST", "/api/proposals/p-1/items/validation", new StringContent("""{"path":" ","value":"1"}""", Encoding.UTF8, "application/json"));

        await answer.AssertMalformedAsync("operation", "itemName", "path");
    }

    private async Task<HttpResponseMessage> SendAsync(string method, string route, HttpContent? body)
    {
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), route) { Content = body };
        request.Headers.Add(TestIdentity.Header, "checkout-team");
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    /// <summary>The host as it runs for a customer: what it tells of a request it cannot read depends on it.</summary>
    public sealed class InProduction : FoundryHost
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseEnvironment(Environments.Production);
            builder.ConfigureTestServices(services => services.Configure<KestrelServerOptions>(server =>
                server.Limits.MinRequestBodyDataRate = new MinDataRate(1_000, TimeSpan.FromSeconds(1.1))));
        }
    }
}
