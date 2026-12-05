using Foundry.Api.Traffic;

namespace Foundry.IntegrationTest.Traffic;

/// <summary>The connections of the OTLP receiver, in all and per remote address (E2.1, §11 Innocuité).</summary>
public sealed class ConnectionCountTest
{
    private const string Collector = "10.0.0.7";
    private const string Other = "2001:db8::1";

    [Fact]
    public void One_address_holds_at_most_its_share_and_the_others_still_get_in()
    {
        var count = new ConnectionCount(4, 2);
        Assert.True(count.Admitted(Collector));
        Assert.True(count.Admitted(Collector));
        Assert.False(count.Admitted(Collector));
        Assert.Equal(2, count.OpenFrom(Collector));

        Assert.True(count.Admitted(Other));
        Assert.Equal(3, count.Open());
        count.Released(Collector);
        Assert.True(count.Admitted(Collector));
        Assert.Equal(2, count.OpenFrom(Collector));
    }

    [Fact]
    public void No_address_gets_in_past_the_connections_of_all()
    {
        var count = new ConnectionCount(3, 2);
        Assert.True(count.Admitted(Collector));
        Assert.True(count.Admitted(Collector));
        Assert.True(count.Admitted(Other));
        Assert.False(count.Admitted("10.0.0.8"));
        Assert.Equal(0, count.OpenFrom("10.0.0.8"));
        Assert.Equal(3, count.Open());

        count.Released(Other);
        count.Released(Collector);
        Assert.Equal(1, count.Open());
        Assert.Equal(0, count.OpenFrom(Other));
        Assert.True(count.Admitted("10.0.0.8"));
    }
}
