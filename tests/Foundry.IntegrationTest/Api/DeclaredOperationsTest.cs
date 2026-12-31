using System.Text;

namespace Foundry.IntegrationTest.Api;

/// <summary>What the witness of the contract says of an answer (#1203): nothing when the contract says it all, else what differs and where.</summary>
public sealed class DeclaredOperationsTest
{
    private const string Problem = "application/problem+json";
    private static readonly DeclaredOperation TeamSpaces = DeclaredOperations.Read(FoundryContract.Path).Of("GET", "/api/my-team-spaces")!;

    [Theory]
    [InlineData(503, Problem + "; charset=utf-8", """{"title":"Service Unavailable","status":503,"detail":"try again","reason":"ArchivedSpacesUnreadable","parameters":[]}""")]
    [InlineData(401, null, "")]
    [InlineData(500, null, "")]
    public void An_answer_the_contract_says_differs_in_nothing(int status, string? type, string body) =>
        Assert.Null(TeamSpaces.Difference(status, type, Encoding.UTF8.GetBytes(body)));

    [Theory]
    [InlineData(418, Problem, "{}", "418 is not declared")]
    [InlineData(200, null, "", "200 answers nothing")]
    [InlineData(503, Problem, """{"title":"Service Unavailable","status":503,"detail":"try again","reason":"MicrocksUnavailable","parameters":[]}""", "503 MicrocksUnavailable is not named")]
    [InlineData(503, "text/plain", "yes", "503 answers text/plain")]
    [InlineData(503, null, "yes", "503 answers ")]
    [InlineData(503, Problem, "[]", "should be \"object\"")]
    public void An_answer_the_contract_does_not_say_is_told(int status, string? type, string body, string difference) =>
        Assert.Contains(difference, TeamSpaces.Difference(status, type, Encoding.UTF8.GetBytes(body)), StringComparison.Ordinal);

    [Theory]
    [InlineData("/api/partner/apis/orders/operations/list", "text/plain", "declared as application/json")]
    [InlineData("/api/partner/apis/orders/operations/list.md", "text/plain", "declared as text/markdown")]
    public void An_address_is_the_most_precise_of_the_contract(string address, string type, string declared) =>
        Assert.Contains(declared, DeclaredOperations.Read(FoundryContract.Path).Of("GET", address)!.Difference(200, type, "yes"u8.ToArray()), StringComparison.Ordinal);

    [Fact]
    public void An_address_the_contract_does_not_hold_is_not_held_against_it() =>
        Assert.Null(DeclaredOperations.Read(FoundryContract.Path).Of("GET", "/bff/session/none"));
}
