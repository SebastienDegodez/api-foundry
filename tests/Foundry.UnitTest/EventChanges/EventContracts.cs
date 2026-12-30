namespace Foundry.UnitTest.EventChanges;

/// <summary>Short AsyncAPI contracts of <c>orders-events</c>, one channel <c>orders/created</c>, written for one rule at a time.</summary>
internal static class EventContracts
{
    internal static string Header(string asyncApi, string version = "1.0.0") => $"asyncapi: '{asyncApi}'\ninfo: {{ title: orders-events, version: '{version}' }}\n";

    /// <summary>A contract of the second version: what a client may <c>subscribe</c> to, the API sends.</summary>
    internal static string Second(string way, string message, string version = "1.0.0") =>
        Header("2.6.0", version) + $"channels: {{ orders/created: {{ {way}: {{ message: {message} }} }} }}\n";

    /// <summary>A contract of the third version, its operations written last.</summary>
    internal static string Third(string action, string messages, string named = "") =>
        Header("3.0.0") + $"channels: {{ orders: {{ address: orders/created, {messages} }} }}\noperations:\n  onOrder: {{ action: {action}, channel: {{ $ref: '#/channels/orders' }}{named} }}\n";

    /// <summary>A message of these fields, texts all required.</summary>
    internal static string Message(string name, params string[] fields) =>
        $"{{ name: {name}, payload: {{ type: object, required: [{string.Join(", ", fields)}], properties: {{ {string.Join(", ", fields.Select(field => field + ": { type: string }"))} }} }} }}";

    internal static string OneOf(params string[] messages) => $"{{ oneOf: [ {string.Join(", ", messages)} ] }}";

    internal static string Avro(string schema) =>
        Second("subscribe", $"{{ name: OrderCreated, schemaFormat: 'application/vnd.apache.avro;version=1.9.0', payload: {schema} }}");
}
