using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Infrastructure.ContractCompatibility;
using static Foundry.UnitTest.EventChanges.EventContracts;

namespace Foundry.UnitTest.EventChanges;

/// <summary>
/// What <c>diff.classifier v1</c> says of two AsyncAPI contracts beyond the scenarios of the story: the verdict of each change by the
/// direction of its message, the messages known under another name, and what is told as not compared rather than unchanged.
/// </summary>
public sealed class EventContractComparisonTest
{
    [Theory]
    [InlineData("subscribe", "SEND", "sends", "breaking", "compatible")]
    [InlineData("publish", "RECEIVE", "receives", "breaking", "breaking")]
    public void A_required_field_removed_breaks_both_sides_and_one_added_only_those_who_write_it(string way, string side, string part, string removed, string added)
    {
        var with = Second(way, Message("OrderCreated", "id", "amount"));
        var without = Second(way, Message("OrderCreated", "id"));

        Assert.Equal([$"{side} orders/created · {part} OrderCreated payload amount · property removed · {removed}"], Changes(with, without));
        Assert.Equal([$"{side} orders/created · {part} OrderCreated payload amount · property added · {added}"], Changes(without, with));
    }

    [Theory]
    [InlineData("subscribe", "SEND", "sends", "risky")]
    [InlineData("publish", "RECEIVE", "receives", "compatible")]
    public void A_message_removed_breaks_and_one_added_is_risky_for_those_who_receive_it(string way, string side, string part, string added)
    {
        var one = Second(way, Message("OrderCreated", "id"));
        var two = Second(way, OneOf(Message("OrderCreated", "id"), Message("OrderPaid", "id")));

        Assert.Equal([$"{side} orders/created · {part} OrderPaid · message added · {added}"], Changes(one, two));
        Assert.Equal([$"{side} orders/created · {part} OrderPaid · message removed · breaking"], Changes(two, one));
    }

    [Theory]
    [InlineData("subscribe", "SEND")]
    [InlineData("publish", "RECEIVE")]
    public void A_channel_removed_breaks_and_one_added_does_not(string way, string side)
    {
        var none = Header("2.6.0") + "channels: {}\n";
        var one = Second(way, Message("OrderCreated", "id"));

        Assert.Equal([$"{side} orders/created ·  · channel removed · breaking"], Changes(one, none));
        Assert.Equal([$"{side} orders/created ·  · channel added · compatible"], Changes(none, one));
    }

    [Fact]
    public void A_channel_whose_direction_turns_loses_one_side_and_gains_the_other() =>
        Assert.Equal(
            ["RECEIVE orders/created ·  · channel added · compatible", "SEND orders/created ·  · channel removed · breaking"],
            Changes(Second("subscribe", Message("OrderCreated", "id")), Second("publish", Message("OrderCreated", "id"))).Order(StringComparer.Ordinal));

    [Fact]
    public void A_content_is_compared_as_required_and_a_message_that_loses_it_breaks()
    {
        var bare = Second("subscribe", "{ name: OrderCreated }");

        Assert.Equal(["SEND orders/created · sends OrderCreated payload · body removed · breaking"], Changes(Second("subscribe", Message("OrderCreated", "id")), bare));
        Assert.Equal(["SEND orders/created · sends OrderCreated payload · body added · compatible"], Changes(bare, Second("subscribe", Message("OrderCreated", "id"))));
        Assert.Equal(["RECEIVE orders/created · receives OrderCreated payload · body added · breaking"],
            Changes(Second("publish", "{ name: OrderCreated }"), Second("publish", Message("OrderCreated", "id"))));
    }

    [Fact]
    public void The_headers_of_a_message_and_of_its_traits_are_compared_and_declaring_them_at_all_is_no_change()
    {
        const string Traced = "{ name: OrderCreated, headers: { type: object, properties: { traceId: { type: string } } }, traits: [ { headers: { type: object, properties: { tenant: { type: string } } } } ] }";
        var changes = Changes(Second("subscribe", Traced), Second("subscribe", "{ name: OrderCreated }"));

        Assert.Equal(
            ["SEND orders/created · sends OrderCreated header tenant · property removed · breaking", "SEND orders/created · sends OrderCreated header traceId · property removed · breaking"],
            changes.Order(StringComparer.Ordinal));
        Assert.Empty(Changes(Second("subscribe", "{ name: OrderCreated }"), Second("subscribe", "{ name: OrderCreated, headers: { type: object } }")));
    }

    [Theory]
    [InlineData("{ $ref: './traits.yaml#/tenant' }")]
    [InlineData("{ $ref: '#/components/messageTraits/unknown' }")]
    public void The_headers_a_trait_of_another_file_may_declare_are_told_not_compared(string trait)
    {
        var traced = Second("subscribe", $"{{ name: OrderCreated, headers: {{ type: object, properties: {{ traceId: {{ type: string }} }} }}, traits: [ {trait} ] }}");

        var compared = Compared(traced, Second("subscribe", "{ name: OrderCreated }"));

        Assert.Empty(compared.Changes);
        Assert.Equal(["SEND orders/created · sends OrderCreated header · elsewhere"], NotCompared(compared));
        Assert.Equal("unchanged", compared.Compatibility);
    }

    [Theory]
    [InlineData("{ name: orderCreated }", "OrderCreated")]
    [InlineData("{ name: order-created }", "OrderCreated")]
    [InlineData("{ messageId: OrderCreated }", "OrderCreated")]
    [InlineData("{ $ref: '#/components/messages/OrderCreated' }", "OrderCreated")]
    [InlineData("{ $ref: '#/components/messages/Titled' }", "acme.order")]
    [InlineData("{ payload: { type: object } }", "whatever")]
    public void A_message_is_the_same_when_only_the_writing_of_its_name_differs_or_when_one_contract_gives_none(string written, string named)
    {
        const string Shared = "components: { messages: { OrderCreated: { summary: created }, Titled: { name: acme.order } } }\n";
        var compared = Compared(Second("subscribe", written) + Shared, Second("subscribe", $"{{ name: {named}, payload: {{ type: object }} }}"));

        Assert.DoesNotContain(compared.Changes, change => change.Kind == "message");
        Assert.DoesNotContain(Compared(Second("subscribe", $"{{ name: {named} }}"), Second("subscribe", written) + Shared).Changes, change => change.Kind == "message");
    }

    [Fact]
    public void Two_messages_of_different_names_are_one_removed_and_one_added() =>
        Assert.Equal(
            ["SEND orders/created · sends OrderCreated · message removed · breaking", "SEND orders/created · sends OrderPlaced · message added · risky"],
            Changes(Second("subscribe", Message("OrderCreated", "id")), Second("subscribe", Message("OrderPlaced", "id"))));

    [Fact]
    public void What_changes_in_a_message_known_under_another_name_is_placed_under_the_name_in_force() =>
        Assert.Equal(
            ["SEND orders/created · sends OrderCreated payload amount · property removed · breaking"],
            Changes(Second("subscribe", Message("OrderCreated", "id", "amount")), Second("subscribe", Message("order_created", "id"))));

    [Fact]
    public void A_message_the_version_in_force_does_not_name_is_placed_under_the_name_the_proposed_one_gives()
    {
        var unnamed = Second("subscribe", "{ payload: { type: object, required: [id, amount], properties: { id: { type: string }, amount: { type: string } } } }");

        Assert.Equal(["SEND orders/created · sends OrderCreated payload amount · property removed · breaking"], Changes(unnamed, Second("subscribe", Message("OrderCreated", "id"))));
    }

    [Fact]
    public void Messages_of_one_name_and_messages_without_a_name_are_told_apart_by_their_rank()
    {
        var two = Second("subscribe", OneOf(Message("Order", "id"), Message("Order", "total"), "{ payload: { type: object } }", "{ payload: { type: string } }"));
        var one = Second("subscribe", Message("Order", "id"));

        Assert.Equal(
            ["SEND orders/created · sends #1 · message removed · breaking", "SEND orders/created · sends #2 · message removed · breaking", "SEND orders/created · sends Order #2 · message removed · breaking"],
            Changes(two, one).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Two_names_that_differ_only_by_their_writing_in_one_contract_stay_two_messages()
    {
        var two = Second("subscribe", OneOf(Message("OrderCreated", "id"), Message("orderCreated", "id")));

        Assert.Equal(["SEND orders/created · sends orderCreated · message removed · breaking"], Changes(two, Second("subscribe", Message("OrderCreated", "id"))));
        Assert.Equal(["SEND orders/created · sends orderCreated · message added · risky"], Changes(Second("subscribe", Message("OrderCreated", "id")), two));
        Assert.Empty(Changes(two, two));
    }

    [Fact]
    public void A_message_two_operations_of_a_channel_carry_is_one_message()
    {
        var one = Third("send", "messages: { orderCreated: { name: OrderCreated } }");
        var two = one + "  resend: { action: send, channel: { $ref: '#/channels/orders' } }\n";

        Assert.Empty(Changes(one, two));
    }

    [Theory]
    [InlineData("messages: { OrderCreated: { payload: { type: object } } }", "")]
    [InlineData("messages: { OrderCreated: { payload: { type: object } }, OrderPaid: { payload: { type: object } } }", ", messages: [ { $ref: '#/channels/orders/messages/OrderCreated' } ]")]
    public void A_message_of_the_third_version_bears_the_name_of_its_place_in_its_channel(string messages, string named) =>
        Assert.Empty(Changes(Second("subscribe", "{ name: OrderCreated, payload: { type: object } }"), Third("send", messages, named)));

    [Fact]
    public void A_schema_wrapped_alone_in_a_oneOf_with_others_keeps_its_name()
    {
        const string Schemas = "components: { schemas: { Order: { type: object }, Refund: { type: object } } }\n";
        var alone = Second("subscribe", "{ name: OrderCreated, payload: { $ref: '#/components/schemas/Order' } }") + Schemas;
        var both = Second("subscribe", "{ name: OrderCreated, payload: { oneOf: [ { $ref: '#/components/schemas/Order' }, { $ref: '#/components/schemas/Refund' } ] } }") + Schemas;

        Assert.Equal(["SEND orders/created · sends OrderCreated payload [oneOf] Refund · alternative Refund added · risky"], Changes(alone, both));
    }

    [Fact]
    public void A_content_Foundry_does_not_read_is_told_with_its_language_unless_both_contracts_write_it_word_for_word()
    {
        var before = Avro("{ type: record, name: Order, fields: [ { name: id, type: string } ] }");
        var after = Avro("{ type: record, name: Order, fields: [ { name: id, type: long } ] }");

        Assert.Equal(["SEND orders/created · sends OrderCreated payload · format Avro"], NotCompared(Compared(before, after)));
        Assert.Empty(NotCompared(Compared(before, before)));
    }

    [Theory]
    [InlineData("{ type: record, name: Order, fields: [ { name: id, type: { $ref: './id.avsc' } } ] }")]
    [InlineData("{ $ref: './order.avsc' }")]
    public void A_content_written_in_another_file_is_never_told_unchanged(string schema)
    {
        var contract = Avro(schema);

        Assert.Single(Compared(contract, contract).NotCompared);
    }

    [Fact]
    public void A_content_that_turns_from_JSON_Schema_to_Avro_is_told_not_compared_and_never_as_fields_removed()
    {
        var compared = Compared(Second("subscribe", Message("OrderCreated", "id")), Avro("{ type: record, name: Order, fields: [] }"));

        Assert.Empty(compared.Changes);
        Assert.Equal(["SEND orders/created · sends OrderCreated payload · format Avro"], NotCompared(compared));
    }

    [Fact]
    public void A_field_written_in_another_file_is_told_alone_and_the_fields_beside_it_are_compared()
    {
        var before = Second("subscribe", "{ name: OrderCreated, payload: { type: object, properties: { customer: { $ref: './customer.yaml#/Customer' }, amount: { type: string } } } }");
        var after = Second("subscribe", "{ name: OrderCreated, payload: { type: object, properties: { customer: { type: object, properties: { id: { type: string } } } } } }");

        var compared = Compared(before, after);

        Assert.Equal(["SEND orders/created · sends OrderCreated payload amount · property removed · breaking"], Described(compared));
        Assert.Equal(["SEND orders/created · sends OrderCreated payload customer · elsewhere ./customer.yaml#/Customer"], NotCompared(compared));
    }

    [Fact]
    public void What_is_not_compared_in_a_message_removed_is_gone_with_it_and_not_told()
    {
        var before = Second("subscribe", OneOf(Message("OrderCreated", "id"), "{ name: OrderPaid, payload: { $ref: './paid.yaml' } }"));

        var compared = Compared(before, Second("subscribe", Message("OrderCreated", "id")));

        Assert.Equal(["SEND orders/created · sends OrderPaid · message removed · breaking"], Described(compared));
        Assert.Empty(compared.NotCompared);
    }

    [Fact]
    public void A_message_and_a_channel_of_another_file_are_told_with_their_reference()
    {
        var message = Second("subscribe", "{ $ref: './messages.yaml#/OrderCreated' }");
        var channel = Header("2.6.0") + "channels: { orders/created: { $ref: './channels.yaml#/orders' } }\n";

        Assert.Equal(["SEND orders/created · sends #1 · elsewhere ./messages.yaml#/OrderCreated"], NotCompared(Compared(message, message)));
        Assert.Equal(["SEND orders/created ·  · elsewhere", "RECEIVE orders/created ·  · elsewhere"], NotCompared(Compared(channel, channel)));
        Assert.DoesNotContain(Compared(Second("subscribe", Message("OrderCreated", "id")), channel).Changes, change => change.Sign == "removed");
    }

    [Theory]
    [InlineData("operations: {}\n")]
    [InlineData("operations: { onOrder: { action: request, channel: { $ref: '#/channels/orders' } } }\n")]
    public void A_channel_without_a_known_direction_is_told_not_compared(string operations)
    {
        var contract = Header("3.0.0") + "channels: { orders: { address: orders/created, messages: { OrderCreated: { payload: { type: object } } } } }\n" + operations;

        var compared = Compared(contract, contract);

        Assert.Empty(compared.Changes);
        Assert.Equal(["CHANNEL orders/created ·  · unsaid"], NotCompared(compared));
    }

    [Fact]
    public void A_channel_without_address_is_known_by_its_name()
    {
        var with = Header("3.0.0") + "channels: { orders: { messages: {} } }\noperations: { onOrder: { action: send, channel: { $ref: '#/channels/orders' } } }\n";
        var without = Header("3.0.0") + "channels: { orders: { messages: {} } }\n";

        Assert.Equal(["SEND orders ·  · channel removed · breaking"], Changes(with, Header("3.0.0") + "channels: {}\n"));
        Assert.Contains("CHANNEL orders ·  · unsaid", NotCompared(Compared(without, without)));
    }

    [Theory]
    [InlineData("swagger: '2.0'\n", ContractNotReadableReason.NotOpenApi)]
    [InlineData("asyncapi: '2.6.0'\ninfo: {title: a, version: '1'}\nchannels: {}\n", null)]
    [InlineData("openapi: 3.0.3\ninfo: {title: a, version: '1'}\npaths: {}\n", null)]
    public void A_text_is_read_as_the_kind_of_contract_it_is_and_one_of_neither_kind_refused_as_no_OpenAPI_one(string text, ContractNotReadableReason? reason)
    {
        Assert.Equal(reason, (Record.Exception(() => Shapes.Shape(text)) as ContractNotReadableException)?.Reason);
        Assert.Equal(reason, (Record.Exception(() => Shapes.Names(text)) as ContractNotReadableException)?.Reason);
    }

    [Fact]
    public void The_names_of_an_Events_contract_are_those_of_Microcks_by_side_of_channel()
    {
        var names = Shapes.Names(Second("subscribe", Message("OrderCreated", "id")));
        var third = Shapes.Names(Third("receive", "messages: {}"));

        Assert.Equal(("orders-events", "1.0.0", true), (names.Title, names.Version, names.OfEvents));
        Assert.Equal([new IdentifiedOperation("SEND orders/created", "SUBSCRIBE orders/created")], names.Operations);
        Assert.Equal([new IdentifiedOperation("RECEIVE orders/created", "RECEIVE onOrder")], third.Operations);
    }

    private static ContractShapesByKind Shapes => new(new YamlContractShapes(), new EventContractShapes());

    private static ContractCompatibilityViewModel Compared(string current, string proposed) =>
        ContractCompatibilityViews.Classify(Shapes, current, proposed);

    private static IReadOnlyList<string> Changes(string current, string proposed) => Described(Compared(current, proposed));

    private static IReadOnlyList<string> Described(ContractCompatibilityViewModel compared) =>
        [.. compared.Changes.Select(change => $"{change.Operation} · {string.Join(' ', (string[])[change.Part, .. change.Location])} · {string.Join(' ', ((string[])[change.Kind, change.Value, change.Sign]).Where(word => word.Length > 0))} · {change.Verdict}")];

    private static IReadOnlyList<string> NotCompared(ContractCompatibilityViewModel compared) =>
        [.. compared.NotCompared.Select(place => $"{place.Operation} · {string.Join(' ', (string[])[place.Part, .. place.Location])} · {place.Kind} {place.Value}".TrimEnd())];
}
