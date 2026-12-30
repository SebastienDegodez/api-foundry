using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ChannelMocks;

/// <summary>Whether Microcks sends the messages of an operation, the first reason that keeps it from doing so, and where it does.</summary>
public sealed class EventMockTest
{
    private static readonly ApiIdentity Orders = ApiIdentity.Of("orders-events", "1.0.0");
    private static readonly EventMockSender Sender = new(true, new([3, 10]));

    [Theory]
    [InlineData(3, EventMockStanding.Sent)]
    [InlineData(10, EventMockStanding.Sent)]
    [InlineData(5, EventMockStanding.IntervalNotServed)]
    [InlineData(0, EventMockStanding.Stopped)]
    [InlineData(-3, EventMockStanding.Stopped)]
    public void It_sends_at_the_intervals_Microcks_serves(int seconds, EventMockStanding expected) =>
        Assert.Equal(expected, Mock(seconds).StandingWith(Sender, Orders));

    [Fact]
    public void Any_interval_is_served_when_Microcks_does_not_tell_them() =>
        Assert.Equal(EventMockStanding.Sent, Mock(1).StandingWith(new EventMockSender(true, new([])), Orders));

    [Fact]
    public void The_component_switched_off_comes_first_then_a_request_awaited()
    {
        Assert.Equal(EventMockStanding.NoComponent, Mock(0, onRequest: true).StandingWith(new EventMockSender(false, new([3])), Orders));
        Assert.Equal(EventMockStanding.OnRequest, Mock(0, onRequest: true).StandingWith(Sender, Orders));
        Assert.Equal(EventMockStanding.Stopped, Mock(0, protocols: []).StandingWith(Sender, Orders));
    }

    [Fact]
    public void Without_an_example_sent_nor_a_known_protocol_nothing_is_sent()
    {
        Assert.Equal(EventMockStanding.NoExample, Mock(3, protocols: [], channels: []).StandingWith(Sender, Orders));
        Assert.Equal(EventMockStanding.NoProtocol, Mock(3, protocols: []).StandingWith(Sender, Orders));
        Assert.Equal(EventMockStanding.NoProtocol, Mock(3, protocols: ["PULSAR"]).StandingWith(Sender, Orders));
    }

    [Theory]
    [InlineData("KAFKA", true)]
    [InlineData("WS", true)]
    [InlineData("MQTT", false)]
    [InlineData("AMQP", false)]
    [InlineData("NATS", false)]
    [InlineData("GOOGLEPUBSUB", false)]
    [InlineData("SQS", false)]
    [InlineData("SNS", false)]
    [InlineData("IBMMQ", false)]
    public void Only_a_protocol_Microcks_serves_as_shipped_is_confirmed(string protocol, bool confirmed)
    {
        var mock = Mock(3, protocols: ["PULSAR", protocol]);

        Assert.Equal(confirmed, Assert.Single(mock.Routes.Of(Orders)).Confirmed);
        Assert.Equal(confirmed ? EventMockStanding.Sent : EventMockStanding.Unconfirmed, mock.StandingWith(Sender, Orders));
    }

    [Fact]
    public void One_confirmed_protocol_is_enough_to_send() => Assert.Equal(EventMockStanding.Sent, Mock(3, protocols: ["MQTT", "KAFKA"]).StandingWith(Sender, Orders));

    [Fact]
    public void Each_known_protocol_has_its_destinations_each_once()
    {
        var targets = new EventMockRoutes(new(["KAFKA", "PULSAR", "MQTT"]), new(["orders/eu", "orders/us", "orders/eu"])).Of(Orders);

        Assert.Equal(["KAFKA", "MQTT"], targets.Select(target => target.Protocol));
        Assert.Equal(["ordersevents-1.0.0-orders-eu", "ordersevents-1.0.0-orders-us"], targets[0].Destinations.Select(destination => destination.Value));
        Assert.Equal(["ordersevents-1.0.0-orders/eu", "ordersevents-1.0.0-orders/us"], targets[1].Destinations.Select(destination => destination.Value));
    }

    [Fact]
    public void Neither_the_sender_nor_the_API_may_be_missing()
    {
        Assert.Throws<ArgumentNullException>(() => Mock(3).StandingWith(null!, Orders));
        Assert.Throws<ArgumentNullException>(() => Mock(0).StandingWith(Sender, null!));
    }

    private static EventMock Mock(int seconds, bool onRequest = false, string[]? protocols = null, string[]? channels = null) =>
        new(new EventMockPace(seconds, onRequest), new EventMockRoutes(new(protocols ?? ["KAFKA"]), new(channels ?? ["orders"])));
}
