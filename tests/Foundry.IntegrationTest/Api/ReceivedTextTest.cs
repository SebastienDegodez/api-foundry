using System.Net;
using System.Text;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// How the host measures what it receives (#1204), whatever the way it is written: the characters a person counts, in any field, known or not,
/// of a JSON body or of a form. What it refuses, it names by its place, never by its value.
/// </summary>
public sealed class ReceivedTextTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Trial = "/api/portal/apis/acme-payments/operations/one/examples/one/try";
    private const string Visibility = "/api/portal/apis/acme-payments/visibility";

    private static readonly string Long = new('a', 2_001);

    public static TheoryData<string, string, string, string> TooLong() => new()
    {
        { Visibility, $$"""{"visibility":"{{Long}}"}""", "visibility", "TextTooLong" },
        { Visibility, Unknown($$"""{"deep":[1,"{{Long}}"]}"""), "unknown.deep[1]", "TextTooLong" },
        { Visibility, $$"""["{{Long}}"]""", "[0]", "TextTooLong" },
        { Visibility, $"\"{Long}\"", "body", "TextTooLong" },
        { Visibility, $$"""{"visibility":"\u00e9{{Long[1..]}}"}""", "visibility", "TextTooLong" },
        { Visibility, Unknown($"[{string.Join(',', Enumerable.Repeat("1", 1_001))}]"), "unknown", "ListTooLong" },
        { Visibility, Unknown("{" + string.Join(',', Enumerable.Range(0, 1_001).Select(one => $"\"{one}\":1")) + "}"), "unknown", "ListTooLong" },
        { Visibility, Unknown($$"""{"{{Long[..201]}}":1}"""), "unknown", "TextTooLong" },
        { Visibility, $$"""{"{{Long[..201]}}":1}""", "body", "TextTooLong" },
        { Visibility, $$"""{"{{Long[..150]}}":{"{{Long[..50]}}":"{{Long}}"} }""", Long[..150], "TextTooLong" },
        { Visibility, $$"""{"{{Long[..150]}}":{"{{Long[..49]}}":"{{Long}}"} }""", $"{Long[..150]}.{Long[..49]}", "TextTooLong" },
        { Visibility, $$"""{"":"{{Long}}"}""", "body", "TextTooLong" },
        { Visibility, $$"""[{"{{Long[..150]}}":{"{{Long[..150]}}":"{{Long}}"} }]""", "body", "TextTooLong" },
        { Trial, $$"""{"query":[{"name":"a","value":"b"},{"name":"a","value":"{{Long}}{{Long}}{{Long}}{{Long}}"}]}""", "query[1].value", "TextTooLong" },
    };

    [Theory]
    [MemberData(nameof(TooLong), DisableDiscoveryEnumeration = true)]
    public async Task What_is_too_long_is_named_by_its_place(string route, string body, string place, string reason)
    {
        using var answer = await SendAsync(route, Json(body));

        var refusal = await answer.AssertRefusedAsync(HttpStatusCode.BadRequest, reason);
        Assert.Equal(place, refusal.GetProperty("parameters").Strings()[0]);
    }

    public static TheoryData<string> AtTheLimit() => new()
    {
        $$"""{"unknown":"{{string.Concat(Enumerable.Repeat("😀", 2_000))}}","visibility":12}""",
        $$"""{"unknown":"{{string.Concat(Enumerable.Repeat("\\ud83d\\ude00", 2_000))}}","visibility":12}""",
        $$"""{"{{Long[..200]}}":1,"visibility":12}""",
    };

    [Theory]
    [MemberData(nameof(AtTheLimit), DisableDiscoveryEnumeration = true)]
    public async Task What_is_at_its_limit_is_read(string body)
    {
        using var answer = await SendAsync(Visibility, Json(body));

        await answer.AssertMalformedAsync("visibility");
    }

    [Theory]
    [InlineData("""{"unknown":"\ud800","visibility":"public"}""", "unknown")]
    [InlineData("""{"unknown":{"\ud800":1},"visibility":"public"}""", "unknown")]
    [InlineData("""{"visibility":""", "visibility")]
    public async Task What_no_text_holds_is_malformed(string body, string place)
    {
        using var answer = await SendAsync(Visibility, Json(body));

        await answer.AssertMalformedAsync(place);
    }

    [Fact]
    public async Task A_mark_before_the_JSON_hides_nothing()
    {
        var body = new ByteArrayContent([.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes($$"""{"visibility":"{{Long}}"}""")]);
        body.Headers.ContentType = new("application/json");

        using var answer = await SendAsync(Visibility, body);

        await answer.AssertRefusedAsync(HttpStatusCode.BadRequest, "TextTooLong");
    }

    [Theory]
    [InlineData("nope")]
    [InlineData("utf-16")]
    public async Task JSON_in_other_characters_than_the_ones_of_JSON_is_another_type_of_content(string charset)
    {
        var body = new ByteArrayContent(Encoding.UTF8.GetBytes("""{"visibility":"public"}"""));
        body.Headers.TryAddWithoutValidation("Content-Type", $"application/json; charset={charset}");

        using var answer = await SendAsync(Visibility, body);

        await answer.AssertRefusedAsync(HttpStatusCode.UnsupportedMediaType, "UnsupportedMediaType");
    }

    [Theory]
    [InlineData("application/json")]
    [InlineData("application/json; charset=UTF-8")]
    [InlineData("application/json; charset=\"utf-8\"")]
    public async Task JSON_that_names_its_own_characters_is_read(string type)
    {
        var body = new ByteArrayContent(Encoding.UTF8.GetBytes("""{"visibility":12}"""));
        body.Headers.TryAddWithoutValidation("Content-Type", type);

        using var answer = await SendAsync(Visibility, body);

        await answer.AssertMalformedAsync("visibility");
    }

    [Fact]
    public async Task The_name_of_a_file_is_a_text_like_any_other()
    {
        var form = new MultipartFormDataContent { { new StringContent("openapi: 3.1.0"), "contract", Long } };

        using var answer = await SendAsync("/api/contracts", form, "POST");

        var refusal = await answer.AssertRefusedAsync(HttpStatusCode.BadRequest, "TextTooLong");
        Assert.Equal(["contract", "2000"], refusal.GetProperty("parameters").Strings());
    }

    [Fact]
    public async Task The_calls_of_a_browser_session_are_held_to_the_size_of_their_file_alone()
    {
        using var answer = await SendAsync("/api/traffic/har", Json($$$"""{"log":{"version":"1.2","creator":{"name":"test","version":"1"},"entries":[],"comment":"{{{Long}}}"}}"""), "POST");

        Assert.DoesNotContain("TextTooLong", await answer.TextAsync(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/llms.txt", HttpStatusCode.OK)]
    [InlineData("/api/nothing", HttpStatusCode.NotFound)]
    public async Task What_is_no_operation_of_the_API_is_held_to_no_size(string route, HttpStatusCode status)
    {
        using var answer = await SendAsync($"{route}?unknown={Long}", null, "GET");

        Assert.Equal(status, answer.StatusCode);
    }

    [Fact]
    public async Task A_file_read_under_any_type_of_content_is_held_to_the_same_sizes()
    {
        using var answer = await SendAsync("/api/admin/partner-companies/import", new StringContent($$$"""{"company":{"name":"{{{Long}}}"}}""", Encoding.UTF8, "application/octet-stream"), "POST");

        var refusal = await answer.AssertRefusedAsync(HttpStatusCode.BadRequest, "TextTooLong");
        Assert.Equal(["company.name", "2000"], refusal.GetProperty("parameters").Strings());
    }

    /// <summary>A name is the caller's own text: it is never repeated when it is itself too long.</summary>
    [Fact]
    public async Task The_name_of_a_field_is_held_too_in_an_address_and_in_a_form()
    {
        using var address = await SendAsync($"/api/my-team-spaces?{Long[..201]}=1", null, "GET");
        using var field = await SendAsync("/api/contracts", new MultipartFormDataContent { { new StringContent("1"), Long[..201] } }, "POST");
        using var file = await SendAsync("/api/contracts", new MultipartFormDataContent { { new StringContent("1"), Long[..201], "a.yaml" } }, "POST");

        Assert.Equal(["query", "200"], await ToldAsync(address));
        Assert.Equal(["form", "200"], await ToldAsync(field));
        Assert.Equal(["form", "200"], await ToldAsync(file));
    }

    /// <summary>A body that hides many values far down costs no more than another to measure.</summary>
    [Fact]
    public async Task The_place_of_a_value_is_written_only_to_refuse_it()
    {
        var names = Enumerable.Repeat(Long[..200], 50).ToArray();
        var numbers = $"[{string.Join(',', Enumerable.Repeat("1", 1_000))}]";
        var body = Unknown(string.Concat(names.Select(name => $$"""{"{{name}}":""")) + $"[{string.Join(',', Enumerable.Repeat(numbers, 100))}]" + new string('}', names.Length)).Insert(1, "\"visibility\":12,");
        var before = GC.GetTotalAllocatedBytes();

        using var answer = await SendAsync(Visibility, Json(body));

        await answer.AssertMalformedAsync("visibility");
        Assert.InRange(GC.GetTotalAllocatedBytes() - before, 0, 200_000_000);
    }

    [Fact]
    public async Task A_field_keeps_its_longer_size_whatever_its_case()
    {
        using var answer = await SendAsync(Trial, Json($$"""{"Body":"{{Long}}"}"""));

        Assert.DoesNotContain("TextTooLong", await answer.TextAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_body_no_route_reads_is_not_read()
    {
        var body = new ByteArrayContent(Encoding.UTF8.GetBytes($"\"{Long}\""));
        body.Headers.TryAddWithoutValidation("Content-Type", "application/json; charset=iso-8859-1");

        using var answer = await SendAsync("/api/my-team-spaces", body, "GET");

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    [Fact]
    public async Task Someone_not_signed_in_learns_nothing_of_the_sizes()
    {
        using var client = host.CreateClient();

        using var answer = await client.PutAsync(Visibility, Json($$"""{"visibility":"{{Long}}"}"""), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode);
    }

    [Fact]
    public async Task A_call_refused_for_its_size_leaves_its_key_free()
    {
        using var refused = await SendAsync("/api/my-tokens", Json($$"""{"name":"{{Long}}"}"""), "POST", "size-key");
        using var corrected = await SendAsync("/api/my-tokens", Json("""{"name":12}"""), "POST", "size-key");

        Assert.Equal(["name", "2000"], await ToldAsync(refused));
        await corrected.AssertMalformedAsync("name");
    }

    private static async Task<IReadOnlyList<string>> ToldAsync(HttpResponseMessage answer) =>
        [.. (await answer.AssertRefusedAsync(HttpStatusCode.BadRequest, "TextTooLong")).GetProperty("parameters").Strings()];

    private static string Unknown(string value) => $$"""{"unknown":{{value}}}""";

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    private async Task<HttpResponseMessage> SendAsync(string route, HttpContent? body, string? method = null, string? key = null)
    {
        using var client = host.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method ?? (route == Trial ? "POST" : "PUT")), route) { Content = body };
        request.Headers.Add(TestIdentity.Header, "checkout-team,foundry-admins");
        if (key is not null)
        {
            request.Headers.Add("Idempotency-Key", key);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
