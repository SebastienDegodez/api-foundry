using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Time.Testing;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The requests to join a team space through the HTTP API (A2.10, A2.11), in files and in SQLite: Claire, who has no role, asks and takes back; Inès, who
/// administers paiements by her address, answers; Paul, who administers checkout, reads nothing of it, even by its identifier; an answer given
/// is there after a restart. The dated identity of a person signed in to the page is what lets them ask.
/// </summary>
public sealed class JoinRequestsApiTest : IDisposable
{
    private const string Mine = "/api/my-join-requests";
    private const string Answers = "/api/admin/join-requests";
    private const string Administrators = "foundry-admins";
    private const string Nobody = "GRP-ENTREPRISE";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("foundry-join-requests-api-");
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2027, 1, 12, 9, 0, 0, TimeSpan.Zero));

    public void Dispose() => folder.Delete(recursive: true);

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_person_asks_and_the_administrator_of_the_space_accepts(string mode)
    {
        string id;
        await using (var host = await StartedAsync(mode))
        {
            var (_, offered) = await SendAsync(host, "claire", HttpMethod.Get, Mine);
            var (asked, mine) = await SendAsync(host, "claire", HttpMethod.Post, Mine, new { space = "paiements" });
            id = RequestIn(mine).GetProperty("id").GetString()!;
            var (again, refusal) = await SendAsync(host, "claire", HttpMethod.Post, Mine, new { space = "paiements" });

            Assert.Equal("claire@acme.example", Text(offered, "address"));
            Assert.Equal(["""{"space":"checkout","displayName":"Équipe Checkout","request":null}""", """{"space":"paiements","displayName":"Équipe Paiements","request":null}"""],
                offered.GetProperty("spaces").EnumerateArray().Select(space => space.GetRawText()).Where(space => space.Contains("Équipe", StringComparison.Ordinal)));
            Assert.Equal((HttpStatusCode.OK, "waiting"), (asked, RequestIn(mine).GetProperty("standing").GetString()));
            Assert.Equal((HttpStatusCode.Conflict, "JoinRequestAlreadyWaiting"), (again, Proposals.Refusal(refusal)));
        }

        await using var restarted = Host(mode);
        var (_, waiting) = await SendAsync(restarted, "ines", HttpMethod.Get, Answers);
        var (accepted, left) = await SendAsync(restarted, "ines", HttpMethod.Post, $"{Answers}/{id}/acceptance", new { });
        var (_, spaces) = await SendAsync(restarted, "claire", HttpMethod.Get, "/api/my-team-spaces");
        var (_, roles) = await SendAsync(restarted, "ines", HttpMethod.Get, "/api/admin/team-spaces/paiements/roles");
        var (second, gone) = await SendAsync(restarted, "nadia", HttpMethod.Post, $"{Answers}/{id}/refusal", groups: Administrators);

        Assert.Equal($$"""
            {"answerable":true,"requests":[{"id":"{{id}}","space":"paiements","displayName":"Équipe Paiements","person":"claire","address":"claire@acme.example","at":"2027-01-12T09:00:00+00:00","proposedRole":"contributor","withoutAdministrator":false}],"page":{{ContractApiTest.FirstPage(1)}}}
            """, waiting.GetRawText());
        Assert.Equal((HttpStatusCode.OK, """{"answerable":true,"requests":[]}"""), (accepted, left.GetRawText()));
        Assert.Contains("paiements", spaces.GetRawText(), StringComparison.Ordinal);
        var decision = roles.GetProperty("decisions")[0];
        Assert.Equal(("claire@acme.example", "contributor", "ines"), (Text(decision, "name"), Text(decision, "to"), Text(decision, "person")));
        Assert.Equal((HttpStatusCode.NotFound, "JoinRequestNotWaiting"), (second, Proposals.Refusal(gone)));
    }

    [Theory]
    [InlineData("file")]
    [InlineData("sqlite")]
    public async Task A_request_refused_is_read_so_then_asked_again_and_taken_back(string mode)
    {
        await using var host = await StartedAsync(mode);
        var first = await AskedAsync(host, "claire");

        var (refused, _) = await SendAsync(host, "ines", HttpMethod.Post, $"{Answers}/{first}/refusal");
        var (_, read) = await SendAsync(host, "claire", HttpMethod.Get, Mine);
        var second = await AskedAsync(host, "claire");
        var (others, kept) = await SendAsync(host, "karim", HttpMethod.Delete, $"{Mine}/{second}");
        var (takenBack, left) = await SendAsync(host, "claire", HttpMethod.Delete, $"{Mine}/{second}");

        Assert.Equal((HttpStatusCode.OK, "refused"), (refused, Text(RequestIn(read), "standing")));
        Assert.Equal((HttpStatusCode.NotFound, "JoinRequestNotWaiting"), (others, Proposals.Refusal(kept)));
        Assert.Equal((HttpStatusCode.OK, JsonValueKind.Null), (takenBack, RequestIn(left).ValueKind));
    }

    // AC-05: the very same answer as for a request that never was.
    [Theory]
    [InlineData("acceptance")]
    [InlineData("refusal")]
    public async Task The_request_of_another_space_is_not_told_even_by_its_identifier(string answer)
    {
        await using var host = await StartedAsync("file");
        var id = await AskedAsync(host, "claire");

        var (_, seen) = await SendAsync(host, "paul", HttpMethod.Get, Answers);
        var (status, refusal) = await SendAsync(host, "paul", HttpMethod.Post, $"{Answers}/{id}/{answer}");
        var (unknown, same) = await SendAsync(host, "paul", HttpMethod.Post, $"{Answers}/{Guid.NewGuid()}/{answer}");
        var (unreadable, _) = await SendAsync(host, "paul", HttpMethod.Post, $"{Answers}/none/{answer}");
        var (_, waiting) = await SendAsync(host, "ines", HttpMethod.Get, Answers);

        Assert.Equal($$"""{"answerable":true,"requests":[],"page":{{ContractApiTest.FirstPage(0)}}}""", seen.GetRawText());
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.NotFound), (status, unknown, unreadable));
        Assert.Equal((Text(same, "reason"), Text(same, "detail")), (Text(refusal, "reason"), Text(refusal, "detail")));
        Assert.Equal(1, waiting.GetProperty("requests").GetArrayLength());
    }

    // An agent of Inès, a call that does not come from the page, and a service account of the administrators: none answers in the name of a person.
    [Theory]
    [InlineData("acceptance")]
    [InlineData("refusal")]
    public async Task Only_a_person_signed_in_to_the_page_answers(string answer)
    {
        await using var host = await StartedAsync("file");
        var route = $"{Answers}/{await AskedAsync(host, "claire")}/{answer}";
        var karim = new { kind = "person", name = "karim@acme.example", role = "reader" };

        var (agent, byAgent) = await SendAsync(host, "ines", HttpMethod.Post, route, prepare: request => request.Headers.Add(TestIdentity.AgentSpaceHeader, "paiements"));
        var (undated, notThePage) = await SendAsync(host, "ines", HttpMethod.Post, route, prepare: request => request.Headers.Remove(TestIdentity.IssuedAtHeader));
        var (service, byService) = await SendAsync(host, null, HttpMethod.Post, route, groups: Administrators);
        var (_, waiting) = await SendAsync(host, "ines", HttpMethod.Get, Answers);
        var (roles, noRoleGiven) = await SendAsync(host, "ines", HttpMethod.Put, "/api/admin/team-spaces/paiements/roles", karim, prepare: request => request.Headers.Add(TestIdentity.AgentSpaceHeader, "paiements"));

        Assert.Equal((HttpStatusCode.Forbidden, "WebSignInRequired"), (agent, Proposals.Refusal(byAgent)));
        Assert.Equal((HttpStatusCode.Forbidden, "WebSignInRequired"), (undated, Proposals.Refusal(notThePage)));
        Assert.Equal((HttpStatusCode.Forbidden, "AddressNotVerified"), (service, Proposals.Refusal(byService)));
        Assert.Equal(1, waiting.GetProperty("requests").GetArrayLength());
        Assert.Equal((HttpStatusCode.Forbidden, "MembersManagementMissing"), (roles, Proposals.Refusal(noRoleGiven)));
    }

    [Fact]
    public async Task A_provider_that_says_nothing_of_the_address_lets_nobody_ask()
    {
        await using var host = await StartedAsync("file");

        var (_, offered) = await SendAsync(host, null, HttpMethod.Get, Mine);
        var (status, refusal) = await SendAsync(host, null, HttpMethod.Post, Mine, new { space = "paiements" });

        Assert.Equal($$"""{"address":null,"spaces":[],"page":{{ContractApiTest.FirstPage(0)}}}""", offered.GetRawText());
        Assert.Equal((HttpStatusCode.Forbidden, "AddressNotVerified", "votre adresse n'est pas vérifiée, contactez un administrateur"), (status, Proposals.Refusal(refusal), Text(refusal, "detail")));
    }

    [Fact]
    public async Task What_cannot_be_read_is_refused_and_changes_nothing()
    {
        await using var host = await StartedAsync("file");
        var id = await AskedAsync(host, "claire");

        var (role, unreadable) = await SendAsync(host, "ines", HttpMethod.Post, $"{Answers}/{id}/acceptance", new { role = "owner" });
        var (space, unnamed) = await SendAsync(host, "claire", HttpMethod.Post, Mine, new { });
        var (unknown, none) = await SendAsync(host, "claire", HttpMethod.Post, Mine, new { space = "inconnu" });
        var (member, answerable) = await SendAsync(host, "karim", HttpMethod.Get, Answers);

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (role, Proposals.Refusal(unreadable)));
        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (space, Proposals.Refusal(unnamed)));
        Assert.Equal((HttpStatusCode.NotFound, "SpaceUnknown"), (unknown, Proposals.Refusal(none)));
        Assert.Equal((HttpStatusCode.OK, $$"""{"answerable":false,"requests":[],"page":{{ContractApiTest.FirstPage(0)}}}"""), (member, answerable.GetRawText()));
    }

    [Fact]
    public async Task Past_ten_requests_in_a_day_none_is_made()
    {
        await using var host = await StartedAsync("file");
        for (var made = 0; made < 10; made++)
        {
            await SendAsync(host, "claire", HttpMethod.Delete, $"{Mine}/{await AskedAsync(host, "claire")}");
        }

        var (status, refusal) = await SendAsync(host, "claire", HttpMethod.Post, Mine, new { space = "checkout" });

        Assert.Equal((HttpStatusCode.TooManyRequests, "TooManyJoinRequests"), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_line_nobody_can_read_stops_the_requests_and_nothing_else()
    {
        await using var host = await StartedAsync("file");
        await AskedAsync(host, "claire");
        await File.AppendAllTextAsync(Path.Combine(folder.FullName, "decisions", ".access", "join-requests.jsonl"), "{\"step\":\"forgotten\"}\n", TestContext.Current.CancellationToken);

        var (status, refusal) = await SendAsync(host, "ines", HttpMethod.Get, Answers);
        var (roles, _) = await SendAsync(host, "ines", HttpMethod.Get, "/api/admin/team-spaces/paiements/roles");

        Assert.Equal((HttpStatusCode.ServiceUnavailable, "JoinRequestsUnreadable"), (status, Proposals.Refusal(refusal)));
        Assert.Equal(HttpStatusCode.OK, roles);
    }

    private static string? Text(JsonElement body, string name) => body.GetProperty(name).GetString();

    private static JsonElement RequestIn(JsonElement mine) => mine.GetProperty("spaces").EnumerateArray().Single(space => Text(space, "space") == "paiements").GetProperty("request");

    private PersonalTokenHost Host(string mode) => new(PersonalTokenHost.StorageIn(folder.FullName, mode), clock);

    /// <summary>paiements, administered by Inès, and checkout, by Paul, both created by Nadia.</summary>
    private async Task<PersonalTokenHost> StartedAsync(string mode)
    {
        var host = Host(mode);
        foreach (var (space, name, administrator) in new[] { ("paiements", "Équipe Paiements", "ines"), ("checkout", "Équipe Checkout", "paul") })
        {
            var (created, _) = await SendAsync(host, "nadia", HttpMethod.Post, "/api/admin/team-spaces", new { space, name }, Administrators);
            var (given, _) = await SendAsync(host, "nadia", HttpMethod.Put, $"/api/admin/team-spaces/{space}/roles", new { kind = "person", name = administrator + "@acme.example", role = "administrator" }, Administrators);
            Assert.True(created is HttpStatusCode.OK or HttpStatusCode.Created, created.ToString());
            Assert.Equal(HttpStatusCode.OK, given);
        }

        return host;
    }

    private async Task<string> AskedAsync(PersonalTokenHost host, string person)
    {
        var (status, mine) = await SendAsync(host, person, HttpMethod.Post, Mine, new { space = "paiements" });
        Assert.Equal(HttpStatusCode.OK, status);
        return Text(RequestIn(mine), "id")!;
    }

    /// <summary>What a person asks signed in to the page, their address verified; that of nobody named, passed over in silence.</summary>
    private async Task<(HttpStatusCode Status, JsonElement Body)> SendAsync(PersonalTokenHost host, string? person, HttpMethod method, string route, object? body = null, string groups = Nobody, Action<HttpRequestMessage>? prepare = null)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route, groups, body);
        request.Headers.Remove("Accept-Language");
        request.Headers.Add("Accept-Language", "fr");
        request.Headers.Add(TestIdentity.SubjectHeader, person ?? "marc");
        request.Headers.Add(TestIdentity.IssuerHeader, "https://id.acme.example");
        request.Headers.Add(TestIdentity.IssuedAtHeader, clock.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        if (person is not null)
        {
            request.Headers.Add(TestIdentity.EmailHeader, person + "@acme.example");
        }

        prepare?.Invoke(request);

        return await Proposals.SendAsync(client, request);
    }
}
