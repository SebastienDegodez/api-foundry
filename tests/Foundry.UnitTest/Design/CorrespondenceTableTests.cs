using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The binding of a flow to its contract (E2.4, §14): by the API's name, else its Microcks label, else a line of the
/// team's mappings; a rule that names two APIs binds nothing and the next decides. Port of CorrespondenceTableTest.java.
/// </summary>
public sealed class CorrespondenceTableTests
{
    private static readonly ApiIdentity Pastry2 = ApiIdentity.Of("API Pastry", "2.0");
    private static readonly ApiIdentity Pastry1 = ApiIdentity.Of("API Pastry", "1.0");
    private static readonly ApiIdentity Orders = ApiIdentity.Of("Order API", "1.3");
    private static readonly string[] RawNames = ["API Pastry", "api_pastry", " api -- pastry ", "(orders svc)", "Commande É1"];

    [Fact]
    public void ANameReadsLowerCaseEachRunOfOtherCharactersOneDash()
    {
        Assert.Equal(
            ["api-pastry", "api-pastry", "api-pastry", "-orders-svc-", "commande-é1"],
            RawNames.Select(name => new FlowName(name).Key));
        Assert.True(new FlowName("API_Pastry").SameAs(new FlowName("api-pastry")));
        Assert.False(new FlowName("api-pastry").SameAs(new FlowName("apipastry")));
    }

    [Fact]
    public void TheApiNameBindsFirstThenTheLabelThenTheMapping()
    {
        var table = new CorrespondenceTable(
        [
            Api(Pastry2, Correspondence(BindingRule.ServiceName, "API Pastry")),
            Api(Orders, Correspondence(BindingRule.ServiceName, "Order API"), Correspondence(BindingRule.MicrocksLabel, "orders-svc"),
                Correspondence(BindingRule.TeamMapping, "api-pastry")),
        ]);

        Assert.Equal(new FlowBinding(Pastry2, BindingRule.ServiceName), table.Bind(new FlowName("api-pastry")));
        Assert.Equal(new FlowBinding(Orders, BindingRule.MicrocksLabel), table.Bind(new FlowName("Orders_Svc")));
        Assert.Null(table.Bind(new FlowName("loyalty-svc")));
    }

    [Fact]
    public void ARuleNamingTwoApisBindsNothingAndTheNextDecides()
    {
        var table = new CorrespondenceTable(
        [
            Api(Pastry1, Correspondence(BindingRule.ServiceName, "API Pastry"), Correspondence(BindingRule.TeamMapping, "api-pastry")),
            Api(Pastry2, Correspondence(BindingRule.ServiceName, "API Pastry")),
        ]);

        Assert.Equal(new FlowBinding(Pastry1, BindingRule.TeamMapping), table.Bind(new FlowName("api-pastry")));
        Assert.Null(new CorrespondenceTable(
        [
            Api(Pastry1, Correspondence(BindingRule.ServiceName, "API Pastry")),
            Api(Pastry2, Correspondence(BindingRule.ServiceName, "API Pastry")),
        ]).Bind(new FlowName("api-pastry")));
    }

    [Fact]
    public void OneApiListedTwiceIsStillOneApi()
    {
        var table = new CorrespondenceTable(
        [
            Api(Orders, Correspondence(BindingRule.TeamMapping, "orders-svc")),
            Api(Orders, Correspondence(BindingRule.TeamMapping, "orders-svc")),
        ]);

        Assert.Equal(new FlowBinding(Orders, BindingRule.TeamMapping), table.Bind(new FlowName("orders-svc")));
        Assert.Equal(2, table.Stream().Count());
    }

    [Fact]
    public void CorrespondencesAreComparedByValue()
    {
        var first = new Correspondences([Correspondence(BindingRule.ServiceName, "Order API")]);
        Assert.Equal(first, new Correspondences([Correspondence(BindingRule.ServiceName, "Order API")]));
        Assert.Equal(first.GetHashCode(), new Correspondences([Correspondence(BindingRule.ServiceName, "Order API")]).GetHashCode());
        Assert.NotEqual(first, new Correspondences([]));
        Assert.False(first.Equals("Order API"));
        Assert.Equal(["service-name", "microcks-label", "team-mapping"], Enum.GetValues<BindingRule>().Select(rule => rule.Identifier()));
    }

    private static ApiCorrespondences Api(ApiIdentity api, params Correspondence[] correspondences) => new(api, new Correspondences(correspondences));

    private static Correspondence Correspondence(BindingRule rule, string name) => new(rule, new FlowName(name));
}
