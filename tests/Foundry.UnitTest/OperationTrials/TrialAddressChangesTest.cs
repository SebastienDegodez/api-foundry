using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.OperationTrials;

/// <summary>The paths and the query strings a contract writes less often: a segment of several parts, an escaped name.</summary>
public sealed class TrialAddressChangesTest
{
    [Fact]
    public void What_stands_around_a_parameter_stays()
    {
        var path = Changed(("version", "2"), ("id", "a b")).PathOn(new OperationKey("GET /v{version}/files/{id}.json"), "/v1/files/f1.json", []);

        Assert.Equal("/v2/files/a%20b.json", path);
    }

    [Theory]
    [InlineData("GET /files/{name}.{format}", "/files/a.json", "name", "b")]
    [InlineData("GET /files/{name}", "/files/a/b", "name", "b")]
    [InlineData("GET /files/.{name}", "/files/.a", "name", ".")]
    [InlineData("GET /files/{name}.", "/files/a.", "name", ".")]
    public void A_value_that_has_no_place_of_its_own_is_refused(string operation, string written, string name, string value) =>
        Assert.Equal(name, Assert.Throws<TrialValueRefusedException>(() => Changed((name, value)).PathOn(new OperationKey(operation), written, [])).Name);

    [Fact]
    public void A_parameter_the_example_writes_escaped_is_known_by_its_name()
    {
        var changes = new TrialAddressChanges(new Dictionary<string, string>(), [new TrialParameter("page size", "2"), new TrialParameter("filter[é]", "")]);

        Assert.Equal("page%20size=2&filter%5B%C3%A9%5D=", changes.QueryOn("page+size=1&filter%5B%C3%A9%5D=a", []));
    }

    [Theory]
    [InlineData("GET /methods/{id}", "/methods/m1", "default", "GET /methods/default")]
    [InlineData("GET /methods/{id}", "/methods/m1", "a.json", "GET /methods/{id}.json")]
    public void A_value_that_writes_the_path_of_another_operation_is_refused(string operation, string written, string value, string other) =>
        Assert.Equal("id", Assert.Throws<TrialValueRefusedException>(() => Changed(("id", value)).PathOn(new OperationKey(operation), written, [new OperationKey(operation), new OperationKey(other)])).Name);

    [Theory]
    [InlineData("GET /methods/{id}", "/methods/m1", "default", "DELETE /methods/default")]
    [InlineData("GET /methods/{id}", "/methods/m1", "default", "GET /methods/default/fees")]
    [InlineData("GET /methods/{id}", "/methods/m1", "m2", "GET /methods/default")]
    [InlineData("GET /methods/{id}", "/methods/m1", "m2", "GET /{kind}/{id}")]
    public void A_value_that_stays_on_the_operation_is_sent(string operation, string written, string value, string other) =>
        Assert.Equal("/methods/" + value, Changed(("id", value)).PathOn(new OperationKey(operation), written, [new OperationKey(operation), new OperationKey(other)]));

    [Fact]
    public void An_address_is_sent_up_to_8000_characters_once_escaped()
    {
        var operation = new OperationKey("GET /p/{id}");
        var longest = new string('x', TrialAddressChanges.LongestWritten - 3);

        Assert.Equal("/p/" + longest, Changed(("id", longest)).PathOn(operation, "/p/1", []));
        Assert.Equal("id", Assert.Throws<TrialValueRefusedException>(() => Changed(("id", longest + "x")).PathOn(operation, "/p/1", [])).Name);
        Assert.Equal("q=a&r=" + longest[3..], Queried("a", longest[3..]).QueryOn("q=1&r=2", []));
        Assert.Equal("r", Assert.Throws<TrialValueRefusedException>(() => Queried("a", longest[2..]).QueryOn("q=1&r=2", [])).Name);
    }

    [Fact]
    public void A_parameter_without_a_name_is_refused() =>
        Assert.Empty(Assert.Throws<TrialValueRefusedException>(() => new TrialAddressChanges(new Dictionary<string, string>(), [new TrialParameter("", "x")]).QueryOn("", [])).Name);

    private static TrialAddressChanges Queried(string q, string r) => new(new Dictionary<string, string>(), [new TrialParameter("q", q), new TrialParameter("r", r)]);

    private static TrialAddressChanges Changed(params (string Name, string Value)[] values) => new(values.ToDictionary(value => value.Name, value => value.Value), null);
}
