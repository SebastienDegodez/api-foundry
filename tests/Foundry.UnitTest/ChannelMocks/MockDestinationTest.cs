using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ChannelMocks;

/// <summary>The destinations of the messages, as the senders of Microcks 1.16.0 name them (minions/async, *ProducerManager.getTopicName).</summary>
public sealed class MockDestinationTest
{
    [Theory]
    [InlineData("KAFKA", "MyordersEvents-1.0.0beta-2-orders-eu-created")]
    [InlineData("GOOGLEPUBSUB", "MyordersEvents-1.0.0beta-2-orders-eu-created")]
    [InlineData("SQS", "MyordersEvents-100beta-2-orders-eu-created")]
    [InlineData("SNS", "MyordersEvents-100beta-2-orders-eu-created")]
    [InlineData("MQTT", "MyordersEvents-1.0.0beta-2-orders/eu/created")]
    [InlineData("AMQP", "MyordersEvents-1.0.0beta-2-orders/eu/created")]
    [InlineData("NATS", "MyordersEvents-1.0.0beta-2-orders/eu/created")]
    [InlineData("IBMMQ", "MyordersEvents_1.0.0beta-2_orders/eu/created")]
    [InlineData("WS", "/api/ws/My+orders-Events/1.0.0+beta-2/orders/eu/created")]
    public void Each_protocol_writes_the_API_its_version_and_the_channel_its_own_way(string protocol, string expected) =>
        Assert.Equal(expected, MockDestination.Of(protocol, ApiIdentity.Of("My orders-Events", "1.0.0 beta-2"), "orders/eu/created")?.Value);

    [Fact]
    public void A_protocol_Foundry_does_not_know_has_no_destination() => Assert.Null(MockDestination.Of("PULSAR", ApiIdentity.Of("Orders", "1"), "orders"));

    [Fact]
    public void Neither_the_API_nor_the_channel_may_be_missing()
    {
        Assert.Throws<ArgumentNullException>(() => MockDestination.Of("KAFKA", null!, "orders"));
        Assert.Throws<ArgumentNullException>(() => MockDestination.Of("PULSAR", ApiIdentity.Of("Orders", "1"), null!));
    }
}
