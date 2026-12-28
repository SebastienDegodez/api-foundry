using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.OperationTrials;

/// <summary>The paths and the query strings a contract writes less often: a segment of several parts, an escaped name.</summary>
public sealed class TrialAddressChangesTest
{
    [Fact]
    public void What_stands_around_a_parameter_stays()
    {
        var path = Changed(("version", "2"), ("id", "a b")).PathOn(new OperationKey("GET /v{version}/files/{id}.json"), "/v1/files/f1.json");

        Assert.Equal("/v2/files/a%20b.json", path);
    }

    [Theory]
    [InlineData("GET /files/{name}.{format}", "/files/a.json", "name", "b")]
    [InlineData("GET /files/{name}", "/files/a/b", "name", "b")]
    [InlineData("GET /files/.{name}", "/files/.a", "name", ".")]
    [InlineData("GET /files/{name}.", "/files/a.", "name", ".")]
    public void A_value_that_has_no_place_of_its_own_is_refused(string operation, string written, string name, string value) =>
        Assert.Equal(name, Assert.Throws<TrialValueRefusedException>(() => Changed((name, value)).PathOn(new OperationKey(operation), written)).Name);

    [Fact]
    public void A_parameter_the_example_writes_escaped_is_known_by_its_name()
    {
        var changes = new TrialAddressChanges(new Dictionary<string, string>(), [new TrialParameter("page size", "2"), new TrialParameter("filter[é]", "")]);

        Assert.Equal("page%20size=2&filter%5B%C3%A9%5D=", changes.QueryOn("page+size=1&filter%5B%C3%A9%5D=a", []));
    }

    private static TrialAddressChanges Changed(params (string Name, string Value)[] values) => new(values.ToDictionary(value => value.Name, value => value.Value), null);
}
