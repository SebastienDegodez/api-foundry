using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// The binding of a flow by the host and the version its contract declares (E2.4): all of them match, a tie between
/// labels is left to a line of the team, and names decide only when no label asks for the host or the version of the flow.
/// </summary>
public sealed class CorrespondenceConditionsTests
{
    private static readonly ApiIdentity Pay1 = ApiIdentity.Of("API Paiement", "1.0");
    private static readonly ApiIdentity Pay2 = ApiIdentity.Of("API Paiement", "2.0");
    private static readonly ApiIdentity Orders = ApiIdentity.Of("API Commande", "1.3");
    private static readonly FlowIdentity OnTheHost = FlowIdentity.Of("gateway", "orders.local", null);

    [Fact]
    public void A_label_that_asks_for_the_host_goes_before_the_name_of_another_api()
    {
        var table = new CorrespondenceTable([Api(Pay1, Name("gateway")), Api(Orders, Label(null, "orders.local", null))]);

        Assert.Equal(new FlowBinding(Orders, BindingRule.MicrocksLabel), table.Bind(OnTheHost));
        Assert.Equal(new FlowBinding(Pay1, BindingRule.ServiceName), table.Bind(FlowIdentity.Of("gateway", "pay.local", null)));
    }

    [Fact]
    public void An_api_its_labels_narrow_still_shares_its_name_with_the_other_versions()
    {
        var declared = Label("api-paiement", null, "2.0.0");
        var table = new CorrespondenceTable([Api(Pay1, Name("API Paiement")), Api(Pay2, declared), Api(Orders, Name("API Commande"))]);

        Assert.Equal(new FlowBinding(Pay2, BindingRule.MicrocksLabel), table.Bind(FlowIdentity.Of("api-paiement", null, "2.0.0")));
        Assert.Null(table.Bind(FlowIdentity.Of("api-paiement", null, "2.0.1")));
        Assert.Null(table.Bind(FlowIdentity.Of("api-paiement", null, null)));
        Assert.Equal(new FlowBinding(Orders, BindingRule.ServiceName), table.Bind(FlowIdentity.Of("api-commande", null, null)));
    }

    [Fact]
    public void A_name_two_apis_share_gives_way_to_the_label_of_one_of_them()
    {
        var table = new CorrespondenceTable(
            [Api(Pay1, Name("API Paiement"), Label("api-paiement", null, null)), Api(Pay2, Label("api-paiement", null, "2.0.0"))]);

        Assert.Equal(new FlowBinding(Pay1, BindingRule.MicrocksLabel), table.Bind(FlowIdentity.Of("api-paiement", null, "1.0.0")));
    }

    [Fact]
    public void Labels_that_tie_never_give_way_to_a_name_only_to_a_line_of_the_team()
    {
        ApiCorrespondences[] tied =
            [Api(Pay1, Name("gateway")), Api(Pay2, Label(null, "orders.local", null)), Api(Orders, Label("gateway", null, null))];

        Assert.Null(new CorrespondenceTable(tied).Bind(OnTheHost));
        Assert.Equal(
            new FlowBinding(Pay1, BindingRule.TeamMapping),
            new CorrespondenceTable([.. tied, Api(Pay1, new Correspondence(BindingRule.TeamMapping, new FlowName("gateway")))]).Bind(OnTheHost));
    }

    [Fact]
    public void An_api_two_labels_of_which_match_is_named_once()
    {
        var table = new CorrespondenceTable([Api(Orders, Label("gateway", null, null), Label(null, "orders.local", null))]);

        Assert.Equal(new FlowBinding(Orders, BindingRule.MicrocksLabel), table.Bind(OnTheHost));
    }

    [Fact]
    public void Without_a_host_nor_a_version_declared_the_name_goes_before_the_label()
    {
        var table = new CorrespondenceTable([Api(Pay1, Name("gateway")), Api(Orders, Label("gateway", null, null))]);

        Assert.Equal(new FlowBinding(Pay1, BindingRule.ServiceName), table.Bind(OnTheHost));
        Assert.Null(table.Bind(FlowIdentity.Of(null, null, null)));
    }

    [Fact]
    public void Everything_a_label_declares_matches()
    {
        var table = new CorrespondenceTable([Api(Orders, Label("gateway", "orders.local", "1.3.0"))]);

        Assert.Equal(Orders, table.Bind(FlowIdentity.Of("Gateway", "ORDERS.local:443", "1.3.0"))?.Api);
        Assert.Null(table.Bind(FlowIdentity.Of("gateway", "orders.local", "1.3.1")));
        Assert.Null(table.Bind(FlowIdentity.Of("gateway", null, "1.3.0")));
        Assert.Null(table.Bind(FlowIdentity.Of("other", "orders.local", "1.3.0")));
        Assert.Null(table.Bind(FlowIdentity.Of(null, "orders.local", "1.3.0")));
    }

    private static ApiCorrespondences Api(ApiIdentity api, params Correspondence[] correspondences) => new(api, new Correspondences(correspondences));

    private static Correspondence Name(string name) => new(BindingRule.ServiceName, new FlowName(name));

    private static Correspondence Label(string? service, string? host, string? version) =>
        new(BindingRule.MicrocksLabel, FlowIdentity.Of(service, host, version));
}
