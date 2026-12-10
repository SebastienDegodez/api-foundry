using Foundry.Domain.Traffic;
using HttpMethod = Foundry.Domain.Traffic.HttpMethod;

namespace Foundry.UnitTest.Traffic;

/// <summary>
/// The rules of a recording no acceptance criterion spells out value by value (E2.17, §11 Données): which headers carry a
/// credential, when a value is masked, and which calls a recording keeps.
/// </summary>
public sealed class RecordingTest
{
    private static readonly ServedHosts Pastry = ServedHosts.Named(
        ["API-Pastry.preprod.local", " ", "api-orders.preprod.local"],
        new Dictionary<string, IEnumerable<string>>
        {
            ["API-Pastry.preprod.local"] = [" Subscription-Key ", " "],
            [" "] = ["ignored"],
        });

    [Theory]
    [InlineData("proxy-authorization", "Basic Zm9vOmJhcg==", true)]
    [InlineData("x-auth-token", "t0k3n", true)]
    [InlineData("x-foundry-token", "fdy_5b0e9c71d4a2e83f2a", true)]
    [InlineData("x-csrf-token", "c5f3a9", true)]
    [InlineData("x-amz-security-token", "IQoJb3JpZ2luX2Vj", true)]
    [InlineData("api-key", "k-1", true)]
    [InlineData("ocp-apim-subscription-key", "0a1b2c", true)]
    [InlineData("x-goog-api-key", "AIzaSy0", true)]
    [InlineData("authorization", "***, Bearer eyJ0", true)]
    public void A_credential_header_is_exposed_unless_its_value_is_masked(string name, string value, bool exposed)
    {
        var recording = new Recording([Call("api-pastry.preprod.local", new() { [name] = value }, [])], new IgnoredEntries(0));

        Assert.Equal(exposed, recording.ExposedCredentials().Any);
        Assert.Equal(exposed ? [name] : [], recording.ExposedCredentials().Headers);
    }

    [Fact]
    public void A_recording_without_call_in_scope_gives_nothing()
    {
        var imported = new Recording([Call("cdn.preprod.local", [], [])], new IgnoredEntries(0)).Within(ServedHosts.Named([]));

        Assert.False(imported.Any);
        Assert.Equal(1, imported.Ignored.Count);
    }

    [Theory]
    [InlineData("X-Amz-Signature=3f2a&X-Amz-Credential=AKIA%2F1", "x-amz-credential,x-amz-signature", "")]
    [InlineData("api_key=&apikey=xxxx", "", "")]
    [InlineData("access_token=redacted", "", "")]
    [InlineData("apikey=1&apikey=***", "apikey", "")]
    [InlineData("size=S&&access_token=***", "", "size=S")]
    [InlineData("access_token&size=S", "", "size=S")]
    public void A_credential_query_parameter_is_exposed_unless_masked_and_never_kept(string query, string exposed, string kept)
    {
        var recording = new Recording([Call("api-pastry.preprod.local", "/pastry?" + query)], new IgnoredEntries(0));

        Assert.Equal(exposed.Length == 0 ? [] : exposed.Split(','), recording.ExposedCredentials(Pastry).QueryParameters);
        Assert.Equal(exposed.Length > 0, recording.ExposedCredentials(Pastry).Any);
        Assert.Equal(kept.Length == 0 ? null : kept, recording.Within(Pastry).Exchanges.All.First().Request.Line.Target.Query);
    }

    [Theory]
    [InlineData("apikey")]
    [InlineData("X-Amz-Signature")]
    [InlineData("X-Amz-Credential")]
    [InlineData("X-Amz-Security-Token")]
    public void A_standard_credential_query_parameter_is_one_at_any_host_and_never_kept(string name)
    {
        var recording = new Recording([Call("cdn.preprod.local", "/pastry?size=S&" + name + "=s3cr3t")], new IgnoredEntries(0));

        Assert.Equal([name.ToLowerInvariant()], recording.ExposedCredentials().QueryParameters);
        Assert.Equal("size=S", recording.Within(ServedHosts.Named(["cdn.preprod.local"])).Exchanges.All.First().Request.Line.Target.Query);
    }

    [Fact]
    public void A_name_a_contract_declares_is_a_credential_only_for_that_team_space()
    {
        var recording = new Recording([Call("api-pastry.preprod.local", "/pastry?subscription-key=abc")], new IgnoredEntries(0));

        Assert.Empty(recording.ExposedCredentials().QueryParameters);
        Assert.Equal(["subscription-key"], recording.ExposedCredentials(Pastry).QueryParameters);
        Assert.True(CredentialQuery.Standard().Names.SetEquals(
            ["access_token", "api_key", "apikey", "x-amz-signature", "x-amz-credential", "x-amz-security-token"]));
    }

    [Fact]
    public void A_blank_name_a_contract_declares_makes_no_unnamed_parameter_a_credential()
    {
        var blankDeclared = ServedHosts.Named(["api-pastry.preprod.local"],
            [new KeyValuePair<string, IEnumerable<string>>("api-pastry.preprod.local", ["  "])]);
        var recording = new Recording([Call("api-pastry.preprod.local", "/pastry?=s3cr3t&size=S")], new IgnoredEntries(0));

        Assert.Empty(recording.ExposedCredentials(blankDeclared).QueryParameters);
        Assert.Equal("=s3cr3t&size=S", recording.Within(blankDeclared).Exchanges.All.First().Request.Line.Target.Query);
    }

    [Fact]
    public void A_host_name_is_lower_case_and_never_blank()
    {
        Assert.Equal(new HostName("api-pastry.preprod.local"), new HostName(" API-Pastry.Preprod.Local "));
        Assert.Throws<ArgumentException>(() => new HostName("  "));
        Assert.True(Pastry.Serves(new HostName("api-pastry.preprod.local")));
        Assert.Equal(2, Pastry.Hosts.Count);
    }

    private static RecordedCall Call(string host, string target)
    {
        var question = target.IndexOf('?', StringComparison.Ordinal);
        var call = Call(host, [], []);
        return new RecordedCall(call.Host, Exchange.Imported(
            new ExchangeRequest(
                new RequestLine(new HttpMethod("GET"), new RequestTarget(question < 0 ? target : target[..question], question < 0 ? null : target[(question + 1)..])),
                call.Exchange.Request.Message),
            call.Exchange.Response));
    }

    private static RecordedCall Call(string host, Dictionary<string, string> request, Dictionary<string, string> response) =>
        new(new HostName(host), Exchange.Imported(
            new ExchangeRequest(
                new RequestLine(new HttpMethod("GET"), new RequestTarget("/pastry/Millefeuille", null)),
                new HttpMessage(new Headers(request), null)),
            new ExchangeResponse(new StatusCode(200), new HttpMessage(new Headers(response), new MessageBody("{}")))));
}
