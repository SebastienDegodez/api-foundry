using Foundry.Domain.Design;

namespace Foundry.UnitTest.EventExamples;

/// <summary>The AsyncAPI contract of the scenarios, <c>orders-events</c>: one message, <c>OrderCreated</c>, in both versions of AsyncAPI.</summary>
internal static class OrdersEvents
{
    private const string Message = """
        headers:
          type: object
          required: [correlationId]
          properties:
            correlationId: {type: string, format: uuid}
        payload:
          type: object
          required: [orderId, amount, currency, channel]
          properties:
            orderId: {type: string, pattern: '^ORD-[0-9]{6}$'}
            amount: {type: integer, minimum: 1, maximum: 1000}
            currency: {type: string}
            channel: {type: string, example: web}
        """;

    /// <summary>The document in the second version, with the channels given besides.</summary>
    internal static ContractDocument Second(string channels = "") => new("orders-events.yaml", $$"""
        asyncapi: 2.6.0
        info: {title: orders-events, version: 1.0.0}
        defaultContentType: application/json
        channels:
          orders/created:
            subscribe:
              message:
                $ref: '#/components/messages/OrderCreated'
        {{Indented(channels, 2)}}
        components:
          messages:
            OrderCreated:
        {{Indented(Message, 6)}}
        """);

    /// <summary>The same in the third version, whose operations are apart from the channels.</summary>
    internal static ContractDocument Third() => new("orders-events.yaml", $$"""
        asyncapi: 3.0.0
        info: {title: orders-events, version: 1.0.0}
        defaultContentType: application/json
        channels:
          created:
            address: orders/created
            messages:
              OrderCreated:
                $ref: '#/components/messages/OrderCreated'
        operations:
          sendOrderCreated:
            action: send
            channel: {$ref: '#/channels/created'}
        components:
          messages:
            OrderCreated:
        {{Indented(Message, 6)}}
        """);

    private static string Indented(string text, int spaces) =>
        string.Join('\n', text.Split('\n').Select(line => line.Length == 0 ? line : new string(' ', spaces) + line));
}
