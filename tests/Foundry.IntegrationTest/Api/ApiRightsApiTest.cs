using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The rights on single APIs through the HTTP API (A2.2, principle 7): an administrator reads them and withdraws one whatever
/// became of the API; one is given on an API the space owns alone; what cannot be read is refused naming it; a member of the
/// team who does not administer it reads them and changes none, and anyone else is refused everything (403).
/// </summary>
public sealed class ApiRightsApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Administrator = "foundry-admins";
    private const string Rights = "/api/admin/team-spaces/payments-team/api-rights";
    private const string Karim = "kind=person&name=karim%40acme.example";

    [Fact]
    public async Task An_administrator_reads_the_rights_of_a_space_where_none_was_given()
    {
        await Send(HttpMethod.Post, "/api/admin/team-spaces", Administrator, new { space = "untouched-team", name = "Untouched" });

        var (status, rights) = await Send(HttpMethod.Get, "/api/admin/team-spaces/untouched-team/api-rights", Administrator);
        var (withdrawn, left) = await Send(HttpMethod.Delete, "/api/admin/team-spaces/untouched-team/api-rights?api=acme-payments&" + Karim, Administrator);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (status, withdrawn));
        const string Nothing = """{"space":"untouched-team","apis":[],"given":[],"decisions":[]}""";
        Assert.Equal((Nothing, Nothing), (rights.GetRawText(), left.GetRawText()));
    }

    [Fact]
    public async Task A_right_is_given_and_explained_on_an_API_of_the_space_alone()
    {
        var (given, refusal) = await Send(HttpMethod.Put, Rights, Administrator, new { kind = "person", name = "karim@acme.example", api = "unknown-api", right = "manage" });
        var (explained, unexplained) = await Send(HttpMethod.Get, Rights + "/explained?api=unknown-api", Administrator);

        Assert.Equal((HttpStatusCode.NotFound, "ApiNotOwnedBySpace"), (given, Proposals.Refusal(refusal)));
        Assert.Equal((HttpStatusCode.NotFound, "ApiNotOwnedBySpace"), (explained, Proposals.Refusal(unexplained)));
    }

    [Theory]
    [InlineData("robot", "karim@acme.example", "acme-payments", "manage")]
    [InlineData("person", "karim", "acme-payments", "manage")]
    [InlineData("group", " ", "acme-payments", "manage")]
    [InlineData("person", "karim@acme.example", " ", "manage")]
    [InlineData("person", "karim@acme.example", "acme-payments", "read")]
    public async Task A_right_that_cannot_be_read_is_refused(string kind, string name, string api, string right)
    {
        var (status, refusal) = await Send(HttpMethod.Put, Rights, Administrator, new { kind, name, api, right });

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("PUT", "")]
    [InlineData("DELETE", "?api=acme-payments&" + Karim)]
    public async Task A_member_of_the_team_who_does_not_administer_it_reads_the_rights_and_changes_none(string method, string route)
    {
        var (status, refusal) = await Send(new HttpMethod(method), Rights + route, Proposals.TeamSpace,
            method == "PUT" ? new { kind = "person", name = "karim@acme.example", api = "acme-payments", right = "manage" } : null);
        var (read, _) = await Send(HttpMethod.Get, Rights, Proposals.TeamSpace);

        Assert.Equal((HttpStatusCode.Forbidden, "MembersManagementMissing", HttpStatusCode.OK), (status, Proposals.Refusal(refusal), read));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/explained?api=acme-payments")]
    public async Task Who_has_no_role_in_the_team_space_reads_nothing_of_it(string route)
    {
        var (status, refusal) = await Send(HttpMethod.Get, Rights + route, "acme/strangers");

        Assert.Equal((HttpStatusCode.Forbidden, "NotATeamSpaceMember"), (status, Proposals.Refusal(refusal)));
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, string groups, object? body = null)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route, groups, body);
        return await Proposals.SendAsync(client, request);
    }
}
