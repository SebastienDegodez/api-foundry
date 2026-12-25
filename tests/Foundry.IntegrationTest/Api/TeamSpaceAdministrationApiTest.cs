using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The creation and the names of the team spaces through the HTTP API (A2.2, principle 7), kept by a host in files: an
/// administrator creates one, opens it to a group and renames it, and its members read its name; an identifier taken by a space of
/// any origin is refused; whoever does not administer the instance is refused the same way, whatever they type.
/// </summary>
public sealed class TeamSpaceAdministrationApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    private const string Administrator = "foundry-admins";
    private const string Spaces = "/api/admin/team-spaces";

    [Fact]
    public async Task An_administrator_creates_a_space_opens_it_to_a_group_then_renames_it()
    {
        const string Group = "GRP-SEC-PAY-0042";

        var (created, first) = await Send(HttpMethod.Post, Spaces, Administrator, new { space = "paiements", name = "Équipe Paiements" });
        await Send(HttpMethod.Put, Spaces + "/paiements/roles", Administrator, new { kind = "group", name = Group, role = "contributor" });
        var (_, mine) = await Send(HttpMethod.Get, "/api/my-team-spaces", Group);
        var (renamed, second) = await Send(HttpMethod.Put, Spaces + "/paiements", Administrator, new { name = "Paiements Europe" });
        var (_, read) = await Send(HttpMethod.Get, Spaces, Group);

        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (created, renamed));
        Assert.Equal(["nadia: paiements True  -> Équipe Paiements"], Told(first));
        Assert.Equal(["nadia: paiements False Équipe Paiements -> Paiements Europe", "nadia: paiements True  -> Équipe Paiements"], Told(second));
        Assert.Equal(("paiements", "Équipe Paiements"), (mine.GetProperty("spaces")[0].GetProperty("name").GetString(), mine.GetProperty("spaces")[0].GetProperty("displayName").GetString()));
        Assert.Equal("""{"spaces":["paiements"],"manageable":false,"names":[{"space":"paiements","name":"Paiements Europe"}],"decisions":[]}""", read.GetRawText());
    }

    [Fact]
    public async Task An_identifier_a_space_born_from_a_role_has_is_taken()
    {
        await Send(HttpMethod.Put, Spaces + "/born-team/roles", Administrator, new { kind = "group", name = "acme/auditors", role = "reader" });

        var (status, refusal) = await Send(HttpMethod.Post, Spaces, Administrator, new { space = "born-team", name = "Born" });

        Assert.Equal((HttpStatusCode.Conflict, "SpaceIdentifierTaken"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("Paiements", "Paiements", "SpaceIdentifierUnreadable")]
    [InlineData("foundry-admins", "Administrators", "SpaceIdentifierReserved")]
    [InlineData("hostile-team", "Paiements\u202Eeporue", "SpaceNameUnreadable")]
    [InlineData(null, null, "SpaceIdentifierUnreadable")]
    public async Task What_cannot_name_a_space_is_refused(string? space, string? name, string reason)
    {
        var (status, refusal) = await Send(HttpMethod.Post, Spaces, Administrator, new { space, name });

        Assert.Equal((HttpStatusCode.UnprocessableEntity, reason), (status, Proposals.Refusal(refusal)));
    }

    [Fact]
    public async Task A_space_nobody_knows_is_not_renamed()
    {
        var (status, refusal) = await Send(HttpMethod.Put, Spaces + "/ghost-team", Administrator, new { name = "Ghost" });

        Assert.Equal((HttpStatusCode.NotFound, "SpaceUnknown"), (status, Proposals.Refusal(refusal)));
    }

    [Theory]
    [InlineData("livraison", "Livraison")]
    [InlineData("payments-team", "Payments")]
    [InlineData("Not A Space", "")]
    public async Task Who_does_not_administer_the_instance_gets_the_same_refusal_whatever_they_type(string space, string name)
    {
        var (creation, refused) = await Send(HttpMethod.Post, Spaces, Proposals.TeamSpace, new { space, name });
        var (renaming, unnamed) = await Send(HttpMethod.Put, $"{Spaces}/{Uri.EscapeDataString(space)}", Proposals.TeamSpace, new { name });
        var (_, listed) = await Send(HttpMethod.Get, Spaces, Administrator);

        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (creation, Proposals.Refusal(refused)));
        Assert.Equal((HttpStatusCode.Forbidden, "NotAnAdministrator"), (renaming, Proposals.Refusal(unnamed)));
        Assert.DoesNotContain("livraison", listed.GetProperty("spaces").EnumerateArray().Select(known => known.GetString()));
    }

    private static IEnumerable<string> Told(JsonElement spaces) => spaces.GetProperty("decisions").EnumerateArray()
        .Where(decision => decision.GetProperty("space").GetString() == "paiements")
        .Select(decision => $"{decision.GetProperty("person")}: {decision.GetProperty("space")} {decision.GetProperty("created")} {decision.GetProperty("from")} -> {decision.GetProperty("to")}");

    private async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string route, string groups, object? body = null)
    {
        using var client = host.CreateClient();
        using var request = Proposals.Request(method, route, groups, body);
        return await Proposals.SendAsync(client, request);
    }
}
