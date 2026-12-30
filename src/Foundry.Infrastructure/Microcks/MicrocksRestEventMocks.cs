using System.Globalization;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Toolkit.JsonTrees;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// Reads, through Microcks' REST API and with reads only, the mock of an Events API version: its examples and how each operation is sent, in
/// <c>GET /api/services/{name}:{version}?messages=true</c> (<c>404 Not Found</c> when Microcks does not hold it), and the component that sends
/// them, in the feature <c>async-api</c> of <c>GET /api/features/config</c>, from which the console of Microcks writes the same addresses. An
/// example without a name gives none.
/// </summary>
internal sealed class MicrocksRestEventMocks(MicrocksReads reads) : IMicrocksEventMocksGateway
{
    private const string Events = "EVENT";
    private const string Endpoint = "endpoint-";

    /// <summary>The hosts Microcks ships as an example of its settings: nothing of the instance answers there, so the broker is not told.</summary>
    private const string ExampleHost = ".try.microcks.io";

    /// <summary>The other addresses Microcks 1.16.0 ships (<c>config/features.properties</c>): it gives them whether the instance set them or not.</summary>
    private static readonly EventMockBroker[] Shipped =
    [
        new("NATS", "localhost:4222"), new("WS", "localhost:8081"), new("AMQP", "localhost:5672"), new("IBMMQ", "localhost:1414"),
        new("GOOGLEPUBSUB", "my-project"), new("SQS", "eu-west-3"), new("SNS", "eu-west-3"),
    ];

    public async ValueTask<EventMocks?> MocksOfAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        var held = await reads.GetOrNoneAsync(
            "/api/services/" + Uri.EscapeDataString(api.Name.Value + ":" + api.Version.Value) + "?messages=true", cancellationToken).ConfigureAwait(false);
        if (held?.Path("service") is not { } service || service.Path("type").AsText(string.Empty) != Events)
        {
            return null;
        }

        var features = await reads.GetOrNoneAsync("/api/features/config", cancellationToken).ConfigureAwait(false);
        var messages = held.Path("messagesMap");
        return new EventMocks(
            Component((features ?? JsonTree.Missing).Path("async-api")),
            [.. service.Path("operations").Elements().Select(operation => Operation(operation, messages, service.Path("sourceArtifact").AsText(string.Empty)))]);
    }

    private static EventMockComponent Component(JsonTree feature) => new(
        string.Equals(feature.Path("enabled").AsText(string.Empty), "true", StringComparison.OrdinalIgnoreCase),
        [.. feature.Path("frequencies").AsText(string.Empty).Split(',').Select(Seconds).OfType<int>()],
        [.. feature.Properties().Where(property => property.Key.StartsWith(Endpoint, StringComparison.Ordinal))
            .Select(property => new EventMockBroker(property.Key[Endpoint.Length..], property.Value.AsText(string.Empty).Trim()))
            .Where(OfTheInstance)]);

    /// <summary>Whether the instance tells this address to its readers: not one Microcks ships, nor one that carries credentials (<c>amqp://user:pass@host</c>).</summary>
    private static bool OfTheInstance(EventMockBroker broker) =>
        broker.Address.Length > 0 && !broker.Address.Contains('@') && !broker.Address.Contains(ExampleHost, StringComparison.OrdinalIgnoreCase) && !Shipped.Contains(broker);

    private static int? Seconds(string written) => int.TryParse(written, NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds) ? seconds : null;

    private static EventOperationMock Operation(JsonTree operation, JsonTree messages, string contract)
    {
        var name = operation.Path("name").AsText(string.Empty);
        return new EventOperationMock(
            name,
            operation.Path("defaultDelay").AsInt(0),
            [.. operation.Path("bindings").Properties().Select(binding => binding.Key)],
            [.. messages.Path(name).Elements().Select(held => Example(held, MicrocksEventAddress.Of(operation), contract)).Where(example => example.Name.Length > 0)])
        {
            OnRequest = operation.Path("reply").Properties().Any(),
        };
    }

    /// <summary>The message of an event, or the one a request and its reply start from.</summary>
    private static EventMockExample Example(JsonTree held, MicrocksEventAddress address, string contract)
    {
        var message = held.Path("eventMessage") is { IsMissing: false } sent ? sent : held.Path("requestMessage");
        var content = message.Path("content").AsText(string.Empty);
        return new EventMockExample(message.Path("name").AsText(string.Empty), [.. MicrocksServiceMessages.Headers(message)], content)
        {
            Channel = AwaitsACall(content) ? null : address.With(message.Path("dispatchCriteria").AsText(string.Empty)),
            OfContract = contract.Length > 0 && message.Path("sourceArtifact").AsText(string.Empty) == contract,
        };
    }

    /// <summary>Whether the content takes a value from the call of another API, which sends it: Microcks then never sends it at an interval.</summary>
    private static bool AwaitsACall(string content) => content.Contains("request.", StringComparison.Ordinal) || content.Contains("response.", StringComparison.Ordinal);
}
