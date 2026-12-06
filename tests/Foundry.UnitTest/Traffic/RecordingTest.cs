using Foundry.Domain.Traffic;
using HttpMethod = Foundry.Domain.Traffic.HttpMethod;

namespace Foundry.UnitTest.Traffic;

/// <summary>
/// The rules of a recording no acceptance criterion spells out value by value (E2.17, §11 Données): which headers carry a
/// credential, when a value is masked, and which calls a recording keeps. Java: RecordingTest.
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
    [InlineData("authorization", "Bearer eyJhbGciOiJIUzI1NiJ9.e30.c2VjcmV0", true)]
    [InlineData("authorization", "Basic Y2xhaXJlOnNlY3JldA==", true)]
    [InlineData("authorization", "eyJhbGciOiJIUzI1NiJ9", true)]
    [InlineData("authorization", "Bearer", false)]
    [InlineData("authorization", "", false)]
    [InlineData("authorization", "Bearer ********", false)]
    [InlineData("authorization", "•••••••• ", false)]
    [InlineData("authorization", "xxxxXXXX", false)]
    [InlineData("authorization", "Bearer ####.##", false)]
    [InlineData("authorization", "[REDACTED]", false)]
    [InlineData("authorization", "Bearer <masked>", false)]
    [InlineData("authorization", "(hidden)", false)]
    [InlineData("authorization", "{removed}", false)]
    [InlineData("authorization", "FILTERED", false)]
    [InlineData("authorization", "Bearer redacted-token", true)]
    [InlineData("proxy-authorization", "Basic Zm9vOmJhcg==", true)]
    [InlineData("cookie", "SESSION=8f14e45f", true)]
    [InlineData("cookie", "***", false)]
    [InlineData("set-cookie", "SESSION=8f14e45f; HttpOnly", true)]
    [InlineData("x-api-key", "k-123456", true)]
    [InlineData("x-auth-token", "t0k3n", true)]
    [InlineData("x-foundry-token", "fdy_5b0e9c71d4a2e83f2a", true)]
    [InlineData("x-csrf-token", "c5f3a9", true)]
    [InlineData("x-amz-security-token", "IQoJb3JpZ2luX2Vj", true)]
    [InlineData("api-key", "k-1", true)]
    [InlineData("ocp-apim-subscription-key", "0a1b2c", true)]
    [InlineData("x-goog-api-key", "AIzaSy0", true)]
    [InlineData("authorization", "***, ***", false)]
    [InlineData("authorization", "***, Bearer eyJ0", true)]
    [InlineData("accept", "application/json", false)]
    [InlineData("x-request-id", "4bf92f3577b34da6", false)]
    public void A_credential_header_is_exposed_unless_its_value_is_masked(string name, string value, bool exposed)
    {
        var recording = new Recording([Call("api-pastry.preprod.local", new() { [name] = value }, [])], new IgnoredEntries(0));

        Assert.Equal(exposed, recording.ExposedCredentials().Any);
        Assert.Equal(exposed ? [name] : [], recording.ExposedCredentials().Headers);
    }

    [Fact]
    public void The_exposed_headers_of_requests_and_responses_are_named_once_sorted()
    {
        var recording = new Recording(
        [
            Call("api-pastry.preprod.local", new() { ["x-api-key"] = "k-1", ["authorization"] = "Bearer a.b.c" }, new() { ["set-cookie"] = "SESSION=1" }),
            Call("cdn.preprod.local", new() { ["authorization"] = "Bearer d.e.f" }, []),
        ], new IgnoredEntries(0));

        Assert.Equal(["authorization", "set-cookie", "x-api-key"], recording.ExposedCredentials().Headers);
    }

    [Fact]
    public void Only_the_calls_to_a_served_host_are_kept_without_their_credential_headers()
    {
        var recording = new Recording(
        [
            Call("api-pastry.preprod.local", new() { ["authorization"] = "Bearer ***", ["accept"] = "application/json" },
                new() { ["set-cookie"] = "[REDACTED]", ["content-type"] = "application/json" }),
            Call("cdn.preprod.local", [], []),
            Call("API-PASTRY.preprod.local", [], []),
        ], new IgnoredEntries(2));

        var imported = recording.Within(Pastry);

        Assert.Equal(2, imported.Exchanges.Count);
        Assert.Equal(3, imported.Ignored.Count);
        Assert.True(imported.Any);
        var kept = imported.Exchanges.All.First();
        Assert.Equal(new Dictionary<string, string> { ["accept"] = "application/json" }, kept.Request.Message.Headers.Values);
        Assert.Equal(new Dictionary<string, string> { ["content-type"] = "application/json" }, kept.Response.Message.Headers.Values);
        Assert.Equal(kept.Request.Line, recording.Calls[0].Exchange.Request.Line);
        Assert.Equal(new MessageBody("{}"), kept.Response.Message.Body);
        Assert.Equal(new Reception(imported.Exchanges, new IgnoredSpans(0)).Ignored, imported.Reception().Ignored);
        Assert.Equal(2, imported.Reception().Exchanges.Count);
    }

    [Fact]
    public void A_recording_without_call_in_scope_gives_nothing()
    {
        var imported = new Recording([Call("cdn.preprod.local", [], [])], new IgnoredEntries(0)).Within(ServedHosts.Named([]));

        Assert.False(imported.Any);
        Assert.Equal(1, imported.Ignored.Count);
    }

    [Theory]
    [InlineData("api_key=k-123&size=S", "api_key", "size=S")]
    [InlineData("size=S&Access_Token=eyJ0", "access_token", "size=S")]
    [InlineData("X-Amz-Signature=3f2a&X-Amz-Credential=AKIA%2F1", "x-amz-credential,x-amz-signature", "")]
    [InlineData("code=FR&key=k1&token=t1&sig=s1&signature=s2", "", "code=FR&key=k1&token=t1&sig=s1&signature=s2")]
    [InlineData("subscription-key=abc&size=S", "subscription-key", "size=S")]
    [InlineData("Subscription-Key=%2A%2A%2A&size=S", "", "size=S")]
    [InlineData("api_key=&apikey=xxxx", "", "")]
    [InlineData("access_token=redacted", "", "")]
    [InlineData("size=S&keyword=k", "", "size=S&keyword=k")]
    [InlineData("apikey=1&apikey=***", "apikey", "")]
    [InlineData("%ZZ=1&api_key=%ZZ", "api_key", "%ZZ=1")]
    [InlineData("=s3cr3t&size=S", "", "=s3cr3t&size=S")]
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
    [InlineData("access_token")]
    [InlineData("api_key")]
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
    public void A_name_one_contract_declares_is_no_credential_at_a_host_that_contract_is_not_served_at()
    {
        var recording = new Recording([Call("api-orders.preprod.local", "/orders?subscription-key=abc")], new IgnoredEntries(0));

        Assert.Empty(recording.ExposedCredentials(Pastry).QueryParameters);
        Assert.Equal("subscription-key=abc", recording.Within(Pastry).Exchanges.All.First().Request.Line.Target.Query);
    }

    [Fact]
    public void A_query_without_credential_is_kept_as_it_is()
    {
        var imported = new Recording([Call("api-pastry.preprod.local", "/pastry")], new IgnoredEntries(0)).Within(Pastry);

        Assert.Null(imported.Exchanges.All.First().Request.Line.Target.Query);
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
        return new RecordedCall(call.Host, new Exchange(
            new ExchangeRequest(
                new RequestLine(new HttpMethod("GET"), new RequestTarget(question < 0 ? target : target[..question], question < 0 ? null : target[(question + 1)..])),
                call.Exchange.Request.Message),
            call.Exchange.Response));
    }

    private static RecordedCall Call(string host, Dictionary<string, string> request, Dictionary<string, string> response) =>
        new(new HostName(host), new Exchange(
            new ExchangeRequest(
                new RequestLine(new HttpMethod("GET"), new RequestTarget("/pastry/Millefeuille", null)),
                new HttpMessage(new Headers(request), null)),
            new ExchangeResponse(new StatusCode(200), new HttpMessage(new Headers(response), new MessageBody("{}")))));
}
