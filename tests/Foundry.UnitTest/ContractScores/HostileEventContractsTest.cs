using System.Diagnostics;
using Foundry.Domain.ContractScores.Contract;
using Foundry.Domain.ContractScores.Grid;
using Foundry.Infrastructure.ContractScores;

namespace Foundry.UnitTest.ContractScores;

/// <summary>
/// A contract is hostile input: a short one whose references fan out, chain or repeat a long part is read in a time that follows
/// its length, and never ends the process. The time is that of a clock, so nothing else runs meanwhile.
/// </summary>
[Collection(Name)]
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class HostileEventContractsTest
{
    private const string Name = "Measured by a clock";

    /// <summary>Far above what each takes, far below what the quadratic or exponential reading of it would.</summary>
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(20);

    [Fact]
    public void Headers_whose_schemas_double_at_each_level_are_read_once() => Assert.Equal(0, EarnedInTime(
        "recognised-duplicates",
        Contract("Shared: { headers: { $ref: '#/components/schemas/A0' } }", Repeat(30, i => $"    A{i}: {{ allOf: [{{ $ref: '#/components/schemas/A{i + 1}' }}, {{ $ref: '#/components/schemas/A{i + 1}' }}] }}\n") + "    A30: { type: object }\n")));

    [Fact]
    public void A_schema_that_contains_itself_twice_ends() => Assert.Equal(5, EarnedInTime(
        "recognised-duplicates",
        Contract("Shared: { headers: { $ref: '#/components/schemas/A' } }", "    A: { allOf: [{ $ref: '#/components/schemas/A' }, { $ref: '#/components/schemas/A' }], properties: { event-id: {} } }\n")));

    [Theory]
    [InlineData("#/x-chain/a")]
    [InlineData("#/components/schemas/a")]
    public void A_chain_of_thousands_of_schemas_does_not_overflow_the_stack(string prefix)
    {
        const int Links = 5_000;
        var chain = Repeat(Links, i => $"    a{i}: {{ allOf: [{{ $ref: '{prefix}{i + 1}' }}] }}\n") + $"    a{Links}: {{ type: object }}\n";
        var message = $"Shared: {{ payload: {{ $ref: '{prefix}0' }}, examples: [{{ payload: {{}} }}] }}";
        var ofComponents = prefix.StartsWith("#/components", StringComparison.Ordinal);

        EarnedInTime("conforming-messages", ofComponents ? Contract(message, chain) : Contract(message, "    X: {}\n") + "x-chain:\n" + chain);
    }

    [Fact]
    public void A_long_schema_shared_by_many_messages_is_built_once()
    {
        const int Many = 1_500;
        var contract = "asyncapi: 3.0.0\nchannels:\n  claims:\n    messages:\n"
            + Repeat(Many, i => $"      m{i}: {{ payload: {{ $ref: '#/components/schemas/Long' }}, examples: [{{ payload: {{ p0: a }} }}] }}\n")
            + "components:\n  schemas:\n    Long:\n      properties:\n" + Repeat(Many, i => $"        p{i}: {{ type: string }}\n");

        // Judging them all is bounded: some of the examples prove nothing.
        Assert.InRange(EarnedInTime("conforming-messages", contract), 1, 5);
    }

    // Thirteen letters, each of them written as itself or by its code: 8 192 spellings of one pointer.
    [Fact]
    public void A_pointer_spelt_in_many_ways_copies_its_target_once()
    {
        const int Spellings = 1 << 13;
        var references = Repeat(Spellings, i => $"        - {{ $ref: '#/{string.Concat(Enumerable.Range(0, 13).Select(bit => (i >> bit & 1) == 1 ? "%61" : "a"))}' }}\n");
        var contract = Contract("Shared: { payload: { $ref: '#/components/schemas/X' }, examples: [{ payload: 1 }] }", "    X:\n      anyOf:\n" + references)
            + "aaaaaaaaaaaaa:\n  enum: [" + Repeat(Spellings, _ => "1, ") + "1]\n";
        var before = GC.GetAllocatedBytesForCurrentThread();

        EarnedInTime("conforming-messages", contract);

        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 1_000_000_000);
    }

    // Each target holds the next one: copied whole at each level, they would weigh the square of the contract.
    [Fact]
    public void Pointers_to_parts_inside_one_another_are_bounded_and_the_example_proves_nothing()
    {
        const int Copies = 400;
        var references = Repeat(Copies, i => $"        - {{ $ref: '#/x-parts/part{i}' }}\n");
        var contract = Contract("Shared: { payload: { $ref: '#/components/schemas/X' }, examples: [{ payload: 1 }] }", "    X:\n      anyOf:\n" + references)
            + "x-parts:\n" + Repeat(Copies, i => $"  part{i}: {{ enum: [{Repeat(i == 0 ? 3_000 : 0, _ => "1, ")}1] }}\n");

        Assert.Equal(5, EarnedInTime("conforming-messages", contract));
        Assert.Equal(0, EarnedInTime("conforming-messages", contract.Replace("payload: 1", "payload: 2", StringComparison.Ordinal)));
    }

    [Fact]
    public void Many_channels_that_refer_to_one_read_its_messages_once()
    {
        const int Many = 2_000;
        var contract = "asyncapi: 2.6.0\nchannels:\n" + Repeat(Many, i => $"  c{i}: {{ $ref: '#/components/channels/shared' }}\n")
            + "components:\n  channels:\n    shared:\n      publish:\n        message:\n          oneOf:\n" + Repeat(Many, _ => "            - { name: a, contentType: text/plain }\n");

        Assert.Equal(5, EarnedInTime("content-format", contract));
    }

    [Fact]
    public void Many_operations_that_refer_to_one_judge_its_access_once()
    {
        const int Many = 2_000;
        var contract = "asyncapi: 3.0.0\nservers: { production: { host: broker } }\noperations:\n" + Repeat(Many, i => $"  o{i}: {{ $ref: '#/components/operations/shared' }}\n")
            + "components:\n  securitySchemes: { desk: { type: plain } }\n  operations:\n    shared:\n      security:\n" + Repeat(Many, _ => "        - { $ref: '#/components/securitySchemes/desk' }\n");

        Assert.Equal(10, EarnedInTime("broker-access", contract));
    }

    // Every reference goes through one whose pointer is as long as the rest of the contract.
    [Fact]
    public void A_long_pointer_many_parts_go_through_is_followed_once()
    {
        const int Many = 10_000;
        var contract = "asyncapi: 3.0.0\nchannels:\n" + Repeat(Many, i => $"  c{i}: {{ $ref: '#/components/channels/shared' }}\n")
            + $"components: {{ channels: {{ shared: {{ $ref: '#{Repeat(5 * Many, _ => "/a")}' }} }} }}\n";

        Assert.Equal(0, EarnedInTime("described-channels", contract));
    }

    [Fact]
    public void A_schema_that_cannot_be_built_costs_as_much_as_one_that_can()
    {
        const int Many = 400;
        var contract = "asyncapi: 3.0.0\nchannels:\n  claims:\n    messages:\n"
            + Repeat(Many, i => $"      m{i}: {{ payload: {{ allOf: [{{ $ref: '#/components/schemas/Long' }}] }}, examples: [{{ payload: {{}} }}] }}\n")
            + "components:\n  schemas:\n    Long:\n      pattern: '['\n      properties:\n" + Repeat(20_000, i => $"        p{i}: {{ type: string }}\n");

        Assert.Equal(0, EarnedInTime("conforming-messages", contract));
    }

    // Each message has a schema of its own around a long one: one is held at a time.
    [Fact]
    public void Many_schemas_around_a_long_one_are_not_held_together()
    {
        const int Many = 40;
        var contract = "asyncapi: 3.0.0\nchannels:\n  claims:\n    messages:\n"
            + Repeat(Many, i => $"      m{i}: {{ payload: {{ allOf: [{{ $ref: '#/components/schemas/Long' }}] }}, examples: [{{ payload: {{}} }}] }}\n")
            + "components:\n  schemas:\n    Long:\n      properties:\n" + Repeat(5_000, i => $"        p{i}: {{ type: string }}\n");

        Assert.Equal(5, EarnedInTime("conforming-messages", contract));
    }

    // Every message has a content of its own, and all of them take the same long list of examples.
    [Theory]
    [InlineData("")]
    [InlineData(", schemaFormat: 'application/vnd.apache.avro'")]
    public void Examples_shared_by_many_messages_are_read_once(string language)
    {
        var contract = "asyncapi: 3.0.0\nchannels:\n  claims:\n    messages:\n"
            + Repeat(10_000, i => $"      m{i}: {{ payload: {{ type: integer }}, traits: [{{ $ref: '#/components/messageTraits/shown' }}]{language} }}\n")
            + "components:\n  messageTraits:\n    shown:\n      examples:\n" + Repeat(40_000, _ => "        - { payload: 1 }\n");

        EarnedInTime("conforming-messages", contract);
    }

    [Fact]
    public void A_schema_made_of_the_same_one_thousands_of_times_is_read_once()
    {
        const int Times = 40_000;
        var parts = Repeat(Times, _ => "        - { $ref: '#/components/schemas/Part' }\n");

        Assert.Equal(5, EarnedInTime(
            "recognised-duplicates",
            Contract("Shared: { headers: { $ref: '#/components/schemas/Whole' } }", "    Part: { properties: { event-id: {} } }\n    Whole:\n      allOf:\n" + parts)));
    }

    // Built again at each message, the two schemas would cost more than what is given to a contract.
    [Fact]
    public void Two_long_schemas_that_messages_take_in_turn_are_each_built_once()
    {
        const int Many = 400;
        var contract = "asyncapi: 3.0.0\nchannels:\n  claims:\n    messages:\n"
            + Repeat(Many, i => $"      m{i}: {{ payload: {{ $ref: '#/components/schemas/Long{i % 2}' }}, examples: [{{ payload: {{ p0: a }} }}] }}\n")
            + "components:\n  schemas:\n" + Repeat(2, schema => $"    Long{schema}:\n      properties:\n" + Repeat(5_000, i => $"        p{i}: {{ type: string }}\n"));

        Assert.Equal(5, EarnedInTime("conforming-messages", contract));
    }

    // The honest case: every message has a content of its own, made of the same large model.
    [Fact]
    public void The_messages_of_a_contract_may_share_a_large_model()
    {
        const int Many = 60;
        var contract = "asyncapi: 3.0.0\nchannels:\n  claims:\n    messages:\n"
            + Repeat(Many, i => $"      m{i}: {{ payload: {{ allOf: [{{ $ref: '#/components/schemas/Model' }}] }}, examples: [{{ payload: {{ p0: a }} }}] }}\n")
            + "components:\n  schemas:\n    Model:\n      properties:\n" + Repeat(10_000, i => $"        p{i}: {{ type: string }}\n");

        Assert.Equal(5, EarnedInTime("conforming-messages", contract));
    }

    [Theory]
    [InlineData("host: '{a}{a}{a}', protocol: kafka, variables: { a: { default: LONG } }")]
    [InlineData("host: 'LONG', protocol: kafka")]
    public void An_address_longer_than_any_is_no_address(string server) => Assert.Equal(0, EarnedInTime(
        "complete-broker", $"asyncapi: 3.0.0\nservers: {{ production: {{ {server} }} }}\n".Replace("LONG", new string('b', 2_049), StringComparison.Ordinal)));

    [Fact]
    public void Settings_shared_by_many_messages_are_read_once()
    {
        const int Many = 5_000;
        var contract = "asyncapi: 3.0.0\nchannels:\n  claims:\n    messages:\n"
            + Repeat(Many, i => $"      m{i}: {{ bindings: {{ $ref: '#/components/messageBindings/none' }}, traits: [{{ $ref: '#/components/messageTraits/bare' }}] }}\n")
            + "components:\n  messageBindings:\n    none:\n" + Repeat(Many, i => $"      p{i}: {{ bindingVersion: '1' }}\n")
            + "  messageTraits:\n    bare:\n      examples:\n" + Repeat(Many, _ => "        - { name: a }\n");

        Assert.Equal(0, EarnedInTime("protocol-settings", contract));
    }

    private static string Contract(string message, string schemas) =>
        $"asyncapi: 3.0.0\nchannels: {{ claims: {{ messages: {{ declared: {{ $ref: '#/components/messages/Shared' }} }} }} }}\ncomponents:\n  messages: {{ {message} }}\n  schemas:\n{schemas}";

    private static string Repeat(int times, Func<int, string> line) => string.Concat(Enumerable.Range(0, times).Select(line));

    private static decimal EarnedInTime(string criterion, string contract)
    {
        var watch = Stopwatch.StartNew();
        var read = Assert.IsType<ContractToScore>(ContractScoresModule.Readings().Read(contract, TestContext.Current.CancellationToken));
        var earned = ScoringGrid.Score(read).Agents.Criteria.Single(points => points.Criterion == criterion).Points.Earned;

        Assert.InRange(watch.Elapsed, TimeSpan.Zero, Bound);
        return earned;
    }
}
