using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The settings two administrators change at once, through the HTTP API: a change decided on what the setting no longer is, is refused
/// (<c>If-Match</c>), and one that names no version is made as before.
/// </summary>
public sealed class SettingVersionsApiTest : IDisposable
{
    private const string Policy = "/api/admin/personal-token-policy";
    private const string Shorter = """{"longestDays":30}""";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-setting-versions-api-");
    private readonly PersonalTokenHost host;

    public SettingVersionsApiTest()
    {
        host = new PersonalTokenHost(PersonalTokenHost.StorageIn(folder.FullName, "file"), Clock);
    }

    public static TheoryData<string, string, string> Settings => new()
    {
        { Policy, Shorter, """{"open":false}""" },
        { "/api/admin/api-claim-validation", """{"active":false}""", """{"active":true}""" },
    };

    public void Dispose()
    {
        host.Dispose();
        folder.Delete(recursive: true);
    }

    [Theory]
    [MemberData(nameof(Settings))]
    public async Task A_change_from_a_version_since_replaced_is_refused_and_from_the_one_that_holds_is_made(string route, string ofThomas, string ofNadia)
    {
        var read = await SendAsync(HttpMethod.Get, route);
        var first = await SendAsync(HttpMethod.Patch, route, ofThomas, read.Tag);

        var refused = await SendAsync(HttpMethod.Patch, route, ofNadia, read.Tag);
        var kept = await SendAsync(HttpMethod.Get, route);
        var made = await SendAsync(HttpMethod.Patch, route, ofNadia, kept.Tag);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK), (read.Status, first.Status, made.Status));
        Assert.Equal((HttpStatusCode.PreconditionFailed, "SettingChanged"), (refused.Status, Proposals.Refusal(JsonDocument.Parse(refused.Body).RootElement)));
        // The read comes by pages (#1070), the answer to a change does not.
        Assert.Equal((first.Tag, first.Body[..^1] + ""","page":{"number":1,"size":30,"total":1}}"""), (kept.Tag, kept.Body));
        Assert.Equal(3, new[] { read.Tag, first.Tag, made.Tag }.Distinct().Count());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("*")]
    [InlineData("\"7\", \"0\"")]
    public async Task A_change_that_names_no_version_or_the_one_that_holds_among_others_is_made(string? read)
    {
        var made = await SendAsync(HttpMethod.Patch, Policy, Shorter, read);

        Assert.Equal((HttpStatusCode.OK, "\"1\""), (made.Status, made.Tag));
    }

    [Theory]
    [InlineData("\"another-tag\"", HttpStatusCode.PreconditionFailed)]
    [InlineData("W/\"0\"", HttpStatusCode.PreconditionFailed)]
    [InlineData("0", HttpStatusCode.BadRequest)]
    public async Task A_tag_Foundry_never_gave_changes_nothing(string read, HttpStatusCode expected)
    {
        var refused = await SendAsync(HttpMethod.Patch, Policy, Shorter, read);

        Assert.Equal((expected, "\"0\""), (refused.Status, (await SendAsync(HttpMethod.Get, Policy)).Tag));
    }

    [Fact]
    public async Task What_Foundry_cannot_read_for_now_says_when_to_ask_again()
    {
        await SendAsync(HttpMethod.Patch, Policy, Shorter);
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "decisions", ".access", "personal-token-policy.jsonl"), "{ torn }\n", Stop);

        var unread = await SendAsync(HttpMethod.Get, Policy);

        Assert.Equal((HttpStatusCode.ServiceUnavailable, TimeSpan.FromSeconds(30)), (unread.Status, unread.Wait));
    }

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    private static FakeTimeProvider Clock => new(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));

    private async Task<Answer> SendAsync(HttpMethod method, string route, string? body = null, string? read = null)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route, "foundry-admins");
        request.Content = body is null ? null : new StringContent(body, new MediaTypeHeaderValue("application/json"));
        request.Headers.Add(TestIdentity.SubjectHeader, "nadia");
        request.Headers.Add(TestIdentity.EmailHeader, "nadia@acme.example");
        request.Headers.Add(TestIdentity.IssuerHeader, "https://id.acme.example");
        request.Headers.Add(TestIdentity.IssuedAtHeader, "1799744400");
        if (read is not null)
        {
            request.Headers.TryAddWithoutValidation("If-Match", read);
        }

        using var response = await client.SendAsync(request, Stop);
        return new Answer(response.StatusCode, response.Headers.ETag?.ToString(), response.Headers.RetryAfter?.Delta, await response.Content.ReadAsStringAsync(Stop));
    }

    private sealed record Answer(HttpStatusCode Status, string? Tag, TimeSpan? Wait, string Body);
}
