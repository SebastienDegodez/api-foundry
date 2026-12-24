using System.Net;
using System.Net.Http.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>Makes the group of a team administrator of its own team space, as an administrator of the instance does: it then manages the APIs of the team.</summary>
internal static class SpaceAdministrators
{
    internal static async Task NameAsync(HttpClient client, string team, string address = "/")
    {
        using var decision = ContractApiTest.Request(HttpMethod.Put, $"{address}api/admin/team-spaces/{team}/roles", "foundry-admins");
        decision.Content = JsonContent.Create(new Dictionary<string, string> { ["kind"] = "group", ["name"] = team, ["role"] = "administrator" });
        using var given = await client.SendAsync(decision, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, given.StatusCode);
    }
}
