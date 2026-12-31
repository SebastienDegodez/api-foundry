using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The roles of a team space through the HTTP API (A2.2, principle 7): an administrator reads, gives and withdraws the role of
/// a group, whose name may hold a <c>/</c>, and the journal names them; what cannot be read is refused naming it; an
/// administrator of the space does the same there, its other members only read, and anyone else is refused (403).
/// </summary>
public sealed class SpaceRolesApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Administrator = "foundry-admins";

    [Fact]
    public async Task An_administrator_gives_then_withdraws_the_role_of_a_group_and_the_journal_names_them()
    {
        await CreateAsync("roles-team");
        const string Roles = "/api/admin/team-spaces/roles-team/roles";

        var (_, untouched) = await Send(HttpMethod.Get, Roles, Administrator);
        var (given, roles) = await Send(HttpMethod.Put, Roles, Administrator, new { kind = "group", name = "acme/auditors", role = "reader" });
        var (withdrawn, left) = await Send(HttpMethod.Delete, Roles + "?kind=group&name=acme%2Fauditors", Administrator);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (given, withdrawn));
        const string Team = """{"kind":"group","name":"roles-team","role":"contributor"}""";
        Assert.Equal($$"""{"space":"roles-team","manageable":true,"roles":[{{Team}}],"decisions":[]}""", untouched.GetRawText());
        Assert.Equal($$"""[{{Team}},{"kind":"group","name":"acme/auditors","role":"reader"}]""", roles.GetProperty("roles").GetRawText());
        Assert.Equal($"[{Team}]", left.GetProperty("roles").GetRawText());
        Assert.Equal(["acme/auditors: reader -> ", "acme/auditors:  -> reader"], left.GetProperty("decisions").EnumerateArray().Select(Told));
        Assert.All(left.GetProperty("decisions").EnumerateArray(), decision => Assert.Equal("nadia", decision.GetProperty("person").GetString()));
    }

    [Fact]
    public async Task An_administrator_gives_a_role_to_a_person_by_their_address()
    {
        await CreateAsync("persons-team");
        var (given, roles) = await Send(HttpMethod.Put, "/api/admin/team-spaces/persons-team/roles", Administrator, new { kind = "person", name = "Karim@acme.example", role = "reader" });
        var (refused, refusal) = await Send(HttpMethod.Put, "/api/admin/team-spaces/persons-team/roles", Administrator, new { kind = "person", name = "Karim", role = "reader" });

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.BadRequest, "MalformedRequest"), (given, refused, Proposals.Refusal(refusal)));
        Assert.Equal("""{"kind":"person","name":"karim@acme.example","role":"reader"}""", roles.GetProperty("roles")[1].GetRawText());
    }

    [Fact]
    public async Task An_administrator_chooses_among_the_team_spaces_known_to_Foundry()
    {
        await CreateAsync("listed-team");
        await Send(HttpMethod.Put, "/api/admin/team-spaces/listed-team/roles", Administrator, new { kind = "group", name = "acme/auditors", role = "reader" });

        var (status, spaces) = await Send(HttpMethod.Get, "/api/admin/team-spaces", Administrator);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("listed-team", spaces.GetProperty("spaces").EnumerateArray().Select(space => space.GetString()));
    }

    [Theory]
    [InlineData("payments-team", "", "reader")]
    [InlineData("payments-team", "acme/auditors", "owner")]
    [InlineData("Payments%20Team", "acme/auditors", "reader")]
    public async Task A_space_a_group_or_a_role_that_cannot_be_read_is_refused(string space, string group, string role)
    {
        var (status, refusal) = await Send(HttpMethod.Put, $"/api/admin/team-spaces/{space}/roles", Administrator, new { kind = "group", name = group, role });

        Assert.Equal((HttpStatusCode.BadRequest, "MalformedRequest"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("PUT", "")]
    [InlineData("DELETE", "?kind=group&name=payments-team")]
    public async Task A_member_of_the_team_who_does_not_administer_it_reads_the_roles_and_changes_none(string method, string query)
    {
        const string Roles = "/api/admin/team-spaces/payments-team/roles";
        var (status, refusal) = await Send(new HttpMethod(method), Roles + query, Proposals.TeamSpace,
            method == "PUT" ? new { kind = "group", name = "payments-team", role = "administrator" } : null);
        var (read, roles) = await Send(HttpMethod.Get, Roles, Proposals.TeamSpace);

        Assert.Equal((HttpStatusCode.Forbidden, "MembersManagementMissing"), (status, Proposals.Refusal(refusal)));
        Assert.Equal((HttpStatusCode.OK, false), (read, roles.GetProperty("manageable").GetBoolean()));
    }

    [Theory]
    [InlineData("checkout-team")]
    [InlineData("unknown-team")]
    public async Task A_team_space_the_person_has_no_role_in_is_refused_the_same_way_whether_it_exists_or_not(string space)
    {
        await Send(HttpMethod.Put, "/api/admin/team-spaces/checkout-team/roles", Administrator, new { kind = "group", name = "acme/auditors", role = "reader" });

        var (status, refusal) = await Send(HttpMethod.Get, $"/api/admin/team-spaces/{space}/roles", Proposals.TeamSpace);

        Assert.Equal((HttpStatusCode.Forbidden, "NotATeamSpaceMember"), (status, Proposals.Refusal(refusal)));
    }

    /// <summary>Without a team space named in the request, whatever the number of theirs: the route names the one it is about.</summary>
    [Fact]
    public async Task An_administrator_of_a_team_space_gives_its_roles_then_leaves_it()
    {
        await CreateAsync("led-team");
        await CreateAsync("other-team");
        const string Roles = "/api/admin/team-spaces/led-team/roles";
        const string Leads = "acme/leads";
        await Send(HttpMethod.Put, Roles, Administrator, new { kind = "group", name = Leads, role = "administrator" });
        await Send(HttpMethod.Put, "/api/admin/team-spaces/other-team/roles", Administrator, new { kind = "group", name = Leads, role = "reader" });

        var (_, spaces) = await Send(HttpMethod.Get, "/api/admin/team-spaces", Leads);
        var (given, roles) = await Send(HttpMethod.Put, Roles, Leads, new { kind = "person", name = "karim@acme.example", role = "contributor" });
        var (left, _) = await Send(HttpMethod.Delete, Roles + "?kind=group&name=acme%2Fleads", Leads);
        var (after, refusal) = await Send(HttpMethod.Get, Roles, Leads);

        Assert.Equal(["led-team", "other-team"], spaces.GetProperty("spaces").EnumerateArray().Select(space => space.GetString()));
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.Forbidden), (given, left, after));
        Assert.True(roles.GetProperty("manageable").GetBoolean());
        Assert.Equal("NotATeamSpaceMember", Proposals.Refusal(refusal));
    }

    /// <summary>Reading only the team space they work in does not keep a person from managing the rights of the one they administer.</summary>
    [Fact]
    public async Task The_role_in_the_working_team_space_does_not_count_for_the_rights_of_another_one()
    {
        await CreateAsync("run-team");
        await CreateAsync("read-team");
        const string Leads = "acme/run-leads";
        await Send(HttpMethod.Put, "/api/admin/team-spaces/run-team/roles", Administrator, new { kind = "group", name = Leads, role = "administrator" });
        await Send(HttpMethod.Put, "/api/admin/team-spaces/read-team/roles", Administrator, new { kind = "group", name = Leads, role = "reader" });

        var (role, _) = await Send(HttpMethod.Put, "/api/admin/team-spaces/run-team/roles", Leads, new { kind = "group", name = "acme/auditors", role = "reader" }, "read-team");
        var (withdrawn, _) = await Send(HttpMethod.Delete, "/api/admin/team-spaces/run-team/api-rights?kind=group&name=acme%2Fauditors&api=acme-payments", Leads, workingIn: "read-team");
        var (given, unowned) = await Send(HttpMethod.Put, "/api/admin/team-spaces/run-team/api-rights", Leads,
            new { kind = "group", name = "acme/auditors", api = "unknown-api", right = "modify" }, "read-team");

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (role, withdrawn));
        Assert.Equal((HttpStatusCode.NotFound, "ApiNotOwnedBySpace"), (given, Proposals.Refusal(unowned)));
    }

    private static string Told(JsonElement decision) =>
        $"{decision.GetProperty("name")}: {decision.GetProperty("from")} -> {decision.GetProperty("to")}";

    private Task CreateAsync(string space) => Send(HttpMethod.Post, "/api/admin/team-spaces", Administrator, new { space, name = space });

    private async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, string groups, object? body = null, string? workingIn = null)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route, groups, body);
        if (workingIn is not null)
        {
            request.Headers.Add("Foundry-Team-Space", workingIn);
        }

        return await Proposals.SendAsync(client, request);
    }
}
