using System.Net;
using System.Text.Json;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The database of the Settings screen (#618 AC-04, design D6), <c>GET /api/storage/connection</c>, in the default mode:
/// the state is kept in files, so there is no database to reach (<c>reachable</c> null), never a refusal; the request
/// still works in one team space of the caller.
/// </summary>
public sealed class StorageConnectionApiTest(FoundryHost host) : IClassFixture<FoundryHost>
{
    [Fact]
    public async Task In_file_mode_the_storage_names_its_mode_and_no_database_to_reach()
    {
        using var response = await Connection("payments-team");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var connection = await ContractApiTest.Body(response);
        Assert.Equal("file", connection.GetProperty("mode").GetString());
        Assert.Equal(JsonValueKind.Null, connection.GetProperty("reachable").ValueKind);
    }

    [Fact]
    public async Task A_caller_of_several_team_spaces_who_names_none_is_refused()
    {
        using var response = await Connection("payments-team, claims-team");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("TeamSpaceNotChosen", (await ContractApiTest.Body(response)).GetProperty("reason").GetString());
    }

    private async Task<HttpResponseMessage> Connection(string groups)
    {
        using var client = host.CreateClient();
        using var request = ContractApiTest.Request(HttpMethod.Get, "/api/storage/connection", groups);
        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }
}
