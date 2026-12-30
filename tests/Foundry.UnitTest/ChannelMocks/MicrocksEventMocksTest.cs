using System.Net;
using System.Net.Sockets;
using System.Text;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.UnitTest.ChannelMocks;

/// <summary>What the answers of Microcks 1.16.0 say of the mock of an Events API: its examples, how each operation is sent, and the component that sends them.</summary>
public sealed class MicrocksEventMocksTest
{
    private const string Features = """
        {"async-api":{"enabled":"true","frequencies":"3,10, 30,x","default-binding":"KAFKA","endpoint-KAFKA":" kafka.acme.test:9092 ","endpoint-WS":"microcks.acme.test:8081",
          "endpoint-AMQP":"","endpoint-MQTT":"my-mqtt-broker.apps.try.microcks.io:1883"},"microcks-hub":{"enabled":"true","endpoint-NATS":"elsewhere"}}
        """;

    private const string Service = """
        {"service":{"name":"Two events","type":"EVENT","version":"1.0.0","sourceArtifact":"events.yaml","operations":[
          {"name":"SUBSCRIBE orders/created","defaultDelay":3,"bindings":{"KAFKA":{"type":"KAFKA"},"WS":{"type":"WS"}},"resourcePaths":["orders/created"]},
          {"name":"SEND announce","defaultDelay":10,"bindings":{"MQTT":{"type":"MQTT"}},"dispatcher":"URI_PARTS","resourcePaths":["orders.de.created","orders.{country}.created"]},
          {"name":"RECEIVE ask","defaultDelay":0,"reply":{"channelAddress":"answers"}}]},
         "messagesMap":{
          "SUBSCRIBE orders/created":[
            {"type":"unidirEvent","eventMessage":{"name":"payée","content":"{\"id\":1}","sourceArtifact":"events.yaml","headers":[{"name":"trace","values":["a","b"]},{"name":"n","values":["3"]}]}},
            {"type":"unidirEvent","eventMessage":{"name":"d'un appel","content":"{\"id\":\"{{request.body/id}}\"}","sourceArtifact":"more.yaml"}},
            {"type":"unidirEvent","eventMessage":{"name":"d'une réponse","content":"{{response.body/id}}"}},
            {"type":"unidirEvent","eventMessage":{"content":"{}"}}],
          "SEND announce":[
            {"type":"unidirEvent","eventMessage":{"name":"fr","content":"{}","dispatchCriteria":"/country=île de/plain"}},
            {"type":"unidirEvent","eventMessage":{"name":"nulle part","content":"{}"}}],
          "RECEIVE ask":[{"type":"requestReplyEvent","requestMessage":{"name":"demande","content":"{\"ask\":1}"},"replyMessage":{"name":"réponse","content":"{}"}}]}}
        """;

    [Fact]
    public async Task The_component_tells_its_intervals_and_the_brokers_of_the_instance_alone()
    {
        var component = (await MocksAsync(Service, Features))!.Component;

        Assert.True(component.Enabled);
        Assert.Equal([3, 10, 30], component.Intervals);
        Assert.Equal([new EventMockBroker("KAFKA", "kafka.acme.test:9092"), new EventMockBroker("WS", "microcks.acme.test:8081")], component.Brokers.OrderBy(broker => broker.Protocol, StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{}")]
    [InlineData("""{"async-api":{"enabled":"false"}}""")]
    public async Task A_Microcks_that_does_not_say_its_component_is_on_has_none(string? features)
    {
        var component = (await MocksAsync(Service, features))!.Component;

        Assert.False(component.Enabled);
        Assert.Empty(component.Intervals);
        Assert.Empty(component.Brokers);
    }

    [Theory]
    [InlineData("KAFKA", "my-cluster-kafka-bootstrap.apps.try.microcks.io")]
    [InlineData("MQTT", "my-mqtt-broker.apps.try.microcks.io")]
    [InlineData("WS", "localhost:8081")]
    [InlineData("NATS", "localhost:4222")]
    [InlineData("AMQP", "localhost:5672")]
    [InlineData("IBMMQ", "localhost:1414")]
    [InlineData("GOOGLEPUBSUB", "my-project")]
    [InlineData("SQS", "eu-west-3")]
    [InlineData("SNS", "eu-west-3")]
    public async Task An_address_Microcks_ships_is_not_that_of_the_instance(string protocol, string shipped) => Assert.Empty(await BrokersAsync(protocol, shipped));

    [Theory]
    [InlineData("NATS", "nats.acme.test:4222")]
    [InlineData("KAFKA", "localhost:9092")]
    [InlineData("AMQP", "localhost:4222")]
    [InlineData("SQS", "eu-west-1")]
    [InlineData("SNS", "eu-west-3 at http://aws.acme.test:4566")]
    public async Task An_address_the_instance_sets_is_told(string protocol, string address) =>
        Assert.Equal([new EventMockBroker(protocol, address)], await BrokersAsync(protocol, address));

    [Theory]
    [InlineData("AMQP", "amqp://user:pass@amqp.acme.test:5672")]
    [InlineData("MQTT", "user:pass@mqtt.acme.test:1883")]
    [InlineData("NATS", "nats://token@nats.acme.test:4222")]
    [InlineData("SQS", "eu-west-1 at http://user:pass@aws.acme.test:4566")]
    public async Task An_address_with_credentials_is_never_kept(string protocol, string address) => Assert.Empty(await BrokersAsync(protocol, address));

    /// <summary>The values as <c>java.net.URLEncoder</c> writes them, which the senders of Microcks call (ProducerManager.replacePartPlaceholders).</summary>
    [Theory]
    [InlineData("a b", "a+b")]
    [InlineData("a+b", "a%2Bb")]
    [InlineData("a~b", "a%7Eb")]
    [InlineData("a*b", "a*b")]
    [InlineData("a%2Ab", "a%252Ab")]
    [InlineData("a-b_c.d", "a-b_c.d")]
    [InlineData("!'()", "%21%27%28%29")]
    public async Task The_value_of_a_parameter_is_written_as_Java_does(string value, string written)
    {
        var service = $$$"""
            {"service":{"type":"EVENT","operations":[{"name":"SEND announce","dispatcher":"URI_PARTS","resourcePaths":["orders/{country}"]}]},
             "messagesMap":{"SEND announce":[{"eventMessage":{"name":"a","content":"{}","dispatchCriteria":"/country={{{value}}}"}}]}}
            """;

        Assert.Equal("orders/" + written, Assert.Single(Assert.Single((await MocksAsync(service, Features))!.Operations).Examples).Channel);
    }

    [Fact]
    public async Task Each_operation_says_how_it_is_sent_and_gives_its_named_examples()
    {
        var operations = (await MocksAsync(Service, Features))!.Operations;

        Assert.Equal([("SUBSCRIBE orders/created", 3, false), ("SEND announce", 10, false), ("RECEIVE ask", 0, true)], operations.Select(operation => (operation.Operation, operation.EverySeconds, operation.OnRequest)));
        Assert.Equal(["KAFKA", "WS"], operations[0].Protocols.Order(StringComparer.Ordinal));
        Assert.Empty(operations[2].Protocols);
        Assert.Equal(["payée", "d'un appel", "d'une réponse"], operations[0].Examples.Select(example => example.Name));
        var paid = operations[0].Examples[0];
        Assert.Equal(("{\"id\":1}", true), (paid.Content, paid.OfContract));
        Assert.Equal([KeyValuePair.Create("trace", "a, b"), KeyValuePair.Create("n", "3")], paid.Headers);
        Assert.All(operations[0].Examples.Skip(1), example => Assert.False(example.OfContract));
        Assert.Equal(("demande", "{\"ask\":1}"), (Assert.Single(operations[2].Examples).Name, operations[2].Examples[0].Content));
    }

    [Fact]
    public async Task An_example_is_sent_on_the_channel_of_its_values_and_not_at_all_when_it_awaits_a_call_or_a_value()
    {
        var operations = (await MocksAsync(Service, Features))!.Operations;

        Assert.Equal(["orders/created", null, null], operations[0].Examples.Select(example => example.Channel));
        Assert.Equal(["orders.%C3%AEle+de.created", null], operations[1].Examples.Select(example => example.Channel));
        Assert.Equal(["ask"], operations[2].Examples.Select(example => example.Channel));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("""{"service":{"type":"REST","operations":[]},"messagesMap":{}}""")]
    public async Task No_mock_is_told_of_an_API_Microcks_does_not_hold_as_Events(string? service) => Assert.Null(await MocksAsync(service, Features));

    [Fact]
    public async Task Without_the_name_of_its_contract_no_example_is_said_to_come_from_it()
    {
        var mocks = await MocksAsync("""{"service":{"type":"EVENT","operations":[{"name":"orders"}]},"messagesMap":{"orders":[{"eventMessage":{"name":"a","content":"{}"}}]}}""", Features);

        var example = Assert.Single(Assert.Single(mocks!.Operations).Examples);
        Assert.Equal(("orders", false), (example.Channel, example.OfContract));
    }

    [Fact]
    public async Task Without_Microcks_nothing_is_read() =>
        await Assert.ThrowsAsync<MicrocksUnavailableException>(async () => await new NoMicrocks().MocksOfAsync(ApiIdentity.Of("Two events", "1.0.0"), TestContext.Current.CancellationToken));

    private static async Task<IReadOnlyList<EventMockBroker>> BrokersAsync(string protocol, string address) =>
        (await MocksAsync(Service, $$$"""{"async-api":{"enabled":"true","endpoint-{{{protocol}}}":"{{{address}}}"}}"""))!.Component.Brokers;

    /// <summary>What is read of a Microcks that gives this service and these features, <c>404 Not Found</c> for one that is none.</summary>
    private static async Task<EventMocks?> MocksAsync(string? service, string? features)
    {
        using var listener = new HttpListener();
        var address = Listen(listener);
        var answering = AnswerAsync(listener, path => path == "/api/features/config" ? features : path == "/api/services/Two%20events%3A1.0.0" ? service : null);
        var mocks = await new MicrocksRestEventMocks(new MicrocksReads(address, TimeSpan.FromSeconds(30), MicrocksServiceAccount.Anonymous()))
            .MocksOfAsync(ApiIdentity.Of("Two events", "1.0.0"), TestContext.Current.CancellationToken);
        listener.Stop();
        await answering;
        return mocks;
    }

    private static Uri Listen(HttpListener listener)
    {
        for (var attempt = 1; ; attempt++)
        {
            using var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var address = $"http://127.0.0.1:{((IPEndPoint)probe.LocalEndpoint).Port}/";
            probe.Stop();
            listener.Prefixes.Add(address);
            try
            {
                listener.Start();
                return new Uri(address);
            }
            catch (HttpListenerException) when (attempt < 5)
            {
                listener.Prefixes.Remove(address);
            }
        }
    }

    private static async Task AnswerAsync(HttpListener listener, Func<string, string?> answer)
    {
        try
        {
            while (true)
            {
                var context = await listener.GetContextAsync();
                var body = answer(context.Request.RawUrl!.Split('?')[0]);
                context.Response.StatusCode = body is null ? 404 : 200;
                context.Response.ContentType = "application/json";
                context.Response.Close(Encoding.UTF8.GetBytes(body ?? string.Empty), willBlock: true);
            }
        }
        catch (Exception stopped) when (stopped is HttpListenerException or InvalidOperationException)
        {
            // The test is over.
        }
    }
}
