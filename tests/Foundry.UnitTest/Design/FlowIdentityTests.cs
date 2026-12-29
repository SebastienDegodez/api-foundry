using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>What identifies a flow (E2.4): its service, its host and its version, as observed and as an API declares them.</summary>
public sealed class FlowIdentityTests
{
    private static readonly ApiIdentity Payment = ApiIdentity.Of("API Paiement", "2.0");

    [Theory]
    [InlineData("orders.recette.example", "orders.recette.example")]
    [InlineData(" Orders.Recette.Example ", "orders.recette.example")]
    [InlineData("orders.recette.example:8443", "orders.recette.example")]
    [InlineData("orders.recette.example.", "orders.recette.example")]
    [InlineData("orders.recette.example.:443", "orders.recette.example")]
    [InlineData("10.0.0.7:80", "10.0.0.7")]
    [InlineData("::1", "::1")]
    [InlineData("[2001:DB8::1]:8443", "2001:db8::1")]
    [InlineData("[::1]", "::1")]
    [InlineData("2001:db8::1", "2001:db8::1")]
    [InlineData("orders:https", "orders:https")]
    [InlineData("orders:", "orders:")]
    public void A_host_reads_in_lower_case_without_its_port_nor_its_final_dot(string written, string read) =>
        Assert.Equal(read, new FlowHost(written).Value);

    [Theory]
    [InlineData("https://orders.recette.example")]
    [InlineData("https://[::1]:8443/orders")]
    [InlineData("orders.recette.example/orders")]
    [InlineData(" ")]
    [InlineData(null)]
    public void A_url_a_path_or_a_blank_is_no_host(string? written)
    {
        Assert.Null(FlowHost.Read(written));
        Assert.Equal(FlowIdentity.Of("orders-svc", null, "1"), FlowIdentity.Of("orders-svc", written, "1"));
    }

    [Fact]
    public void A_version_reads_as_written_without_the_spaces_around_it()
    {
        Assert.Equal("2.0.0-RC1", new FlowVersion(" 2.0.0-RC1 ").Value);
        Assert.NotEqual(new FlowVersion("2.0.0-RC1"), new FlowVersion("2.0.0-rc1"));
    }

    [Fact]
    public void A_blank_text_identifies_nothing()
    {
        Assert.Equal(new FlowIdentity(null, FlowTraits.None), FlowIdentity.Of(" ", " ", " "));
        Assert.Equal(new FlowIdentity(null, FlowTraits.None), FlowIdentity.Of(null, null, null));
    }

    [Fact]
    public void Two_services_of_the_same_key_are_the_same_identity()
    {
        Assert.Equal(FlowIdentity.Of("Orders_Svc", null, null), FlowIdentity.Named(new FlowName("orders-svc")));
        Assert.Equal("orders-svc", FlowIdentity.Of("Orders_Svc", null, null).Service!.Value);
    }

    [Fact]
    public void It_narrows_a_service_as_soon_as_it_asks_for_a_host_or_a_version()
    {
        Assert.False(FlowIdentity.Of("orders-svc", null, null).Narrows());
        Assert.True(FlowIdentity.Of("orders-svc", "orders.local", null).Narrows());
        Assert.True(FlowIdentity.Of("orders-svc", null, "1").Narrows());
    }

    [Fact]
    public void A_version_declared_alone_is_that_of_the_service_named_as_the_api()
    {
        Assert.Equal(FlowIdentity.Of("api-paiement", null, "2.0.0"), FlowIdentity.Of(null, null, "2.0.0").DeclaredBy(Payment));
        Assert.Equal(FlowIdentity.Of("gateway", null, "2.0.0"), FlowIdentity.Of("gateway", null, "2.0.0").DeclaredBy(Payment));
        Assert.Equal(FlowIdentity.Of(null, "pay.local", "2.0.0"), FlowIdentity.Of(null, "pay.local", "2.0.0").DeclaredBy(Payment));
    }

    [Fact]
    public void A_call_matches_each_declaration_that_leaves_out_a_part_of_it()
    {
        Assert.Equal(
            [
                FlowIdentity.Of("s", "h", "v"), FlowIdentity.Of("s", "h", null), FlowIdentity.Of("s", null, "v"), FlowIdentity.Of("s", null, null),
                FlowIdentity.Of(null, "h", "v"), FlowIdentity.Of(null, "h", null), FlowIdentity.Of(null, null, "v"), FlowIdentity.Of(null, null, null),
            ],
            FlowIdentity.Of("s", "h", "v").Declarable());
        Assert.Equal([FlowIdentity.Of("s", null, null), FlowIdentity.Of(null, null, null)], FlowIdentity.Of("s", null, null).Declarable());
        Assert.Equal([FlowIdentity.Of(null, null, null)], FlowIdentity.Of(null, null, null).Declarable());
    }
}
