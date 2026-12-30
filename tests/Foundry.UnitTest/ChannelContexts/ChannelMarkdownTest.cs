using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.ChannelContexts;

/// <summary>Each part of the Markdown of a channel, block by block, by the keys of its labels: what the contract leaves out is said, or left out as on the page.</summary>
public sealed class ChannelMarkdownTest
{
    private static readonly ApiIdentity Orders = ApiIdentity.Of("orders-events", "1.0.0");
    private static readonly CatalogueContent Nothing = new(true, null, []);
    private static readonly CatalogueChannel Silent = new("SEND sendCreated", null, null, [], []);
    private static readonly EventMockViewModel Mute = new(EventMockStanding.NoComponent, null, [], [], 0);

    [Fact]
    public void A_channel_the_contract_says_nothing_of_says_so_part_by_part() => Assert.Equal(
        """
        ## operation.context.operation

        T

        ```text
        SEND sendCreated
        ```

        operation.context.line(ui.channels.direction; ui.channels.direction.unsaid)

        ## ui.channels.message

        ui.channels.message.none

        ## ui.channels.mock

        ui.channels.mock.awaited

        ## ui.channels.servers

        ui.channels.servers.none

        """, Written(Page(Silent)));

    [Fact]
    public void Its_address_its_texts_and_its_accesses_are_written_when_the_contract_gives_them()
    {
        var written = Written(Page(Silent with
        {
            Address = "orders/created",
            Direction = "receives",
            Description = "annonce",
            Purpose = "usage",
            Access = new CatalogueAccess(["plain"], true),
        }));

        Assert.Contains("```text\nSEND sendCreated\norders/created\n```\n\noperation.context.description\n\nT\n\n```text\nannonce\n```\n\n"
            + "operation.context.line(ui.channels.direction; ui.channels.direction.receives)\n\nui.channels.purpose\n\nT\n\n```text\nusage\n```\n\n"
            + "## ui.operations.access\n\nT\n\n```text\nui.operations.access.plainui.operations.access.orui.operations.access.noneOf\n```\n\n## ui.channels.message\n", written, StringComparison.Ordinal);
        Assert.DoesNotContain("ui.channels.parameters", written, StringComparison.Ordinal);
    }

    [Fact]
    public void An_address_the_name_of_the_operation_holds_is_not_written_twice() =>
        Assert.Contains("```text\nSUBSCRIBE orders\n```\n", Written(Page(Silent with { Operation = "SUBSCRIBE orders", Address = "orders" }) with { Operation = "SUBSCRIBE orders" }), StringComparison.Ordinal);

    [Theory]
    [InlineData(ChannelReading.Awaited, "awaited")]
    [InlineData(ChannelReading.Unreadable, "unreadable")]
    [InlineData(ChannelReading.Undescribed, "undescribed")]
    [InlineData(ChannelReading.TooLarge, "tooLarge")]
    public void A_channel_not_read_says_why_and_keeps_its_mock_without_message_nor_server(ChannelReading reading, string key)
    {
        var written = Written(new EventChannelViewModel(Orders, "SEND sendCreated", reading, null, []) { Mock = Mute });

        Assert.Contains("```\n\nui.channels.reading." + key + "\n\n## ui.channels.examples\n\nui.channels.examples.none\n\n## ui.channels.mock\n\nui.channels.mock.noComponent\n", written, StringComparison.Ordinal);
        Assert.DoesNotContain("ui.channels.servers", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_channel_elsewhere_says_that_its_messages_and_its_servers_are_not_known()
    {
        var written = Written(Page(Silent with { Unresolved = true, Servers = ["production"] }));

        Assert.Contains("ui.channels.message.unresolved\n", written, StringComparison.Ordinal);
        Assert.Contains("ui.channels.servers.unresolved\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public void One_message_has_no_number_and_what_it_says_of_itself_is_written_once()
    {
        var written = Written(Page(Silent with { Messages = [new("Created", Nothing) { Title = "Created", ContentType = "json", Description = "dit" }] }));

        Assert.Contains("## ui.channels.message\n\nT\n\n```text\nCreated\njson\ndit\n```\n\nT\n\n```text\nui.channels.content\nui.channels.content.none\n```\n\n## ui", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_message_without_a_word_is_its_content_alone() => Assert.Contains(
        "## ui.channels.message\n\nT\n\n```text\nui.channels.content\nui.channels.content.none\n```\n", Written(Page(Silent with { Messages = [new(null, Nothing)] })), StringComparison.Ordinal);

    [Fact]
    public void Several_messages_are_numbered_from_one()
    {
        var written = Written(Page(Silent with { Messages = [new("A", Nothing), new(null, Nothing) { Headers = Nothing }] }));

        Assert.Contains("## ui.channels.messages\n\n### ui.channels.message.unnamed(1)\n\nT\n\n```text\nA\n```\n", written, StringComparison.Ordinal);
        Assert.Contains("### ui.channels.message.unnamed(2)\n\nT\n\n```text\nui.channels.content\nui.channels.content.none\n```\n\nT\n\n```text\nui.channels.headers\nui.channels.content.none\n```\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_content_says_what_it_is_or_why_its_fields_are_not_written()
    {
        static string First(CatalogueContent content) => Written(Page(Silent with { Messages = [new(null, content)] })).Split("ui.channels.content\n")[1].Split("\n```")[0];
        var field = new CatalogueField("id", "payload", new CatalogueFieldType("string", null, null, null), true, new CatalogueFieldRules([], null, null, null, null, null, null, null));

        Assert.Equal("ui.channels.content.unread\nid · ui.operations.type.string · ui.operations.required", First(new(false, null, [field])));
        Assert.Equal("ui.channels.content.format(Avro)", First(new(true, null, []) { Format = "Avro" }));
        Assert.Equal("ui.operations.type.object", First(new(true, new CatalogueFieldType("object", null, null, null), [])));
        Assert.Equal("ui.operations.answers.list(ui.operations.type.object)", First(new(true, new CatalogueFieldType("array", "object", null, null), [])));
    }

    [Fact]
    public void A_server_says_what_the_contract_leaves_out_and_one_elsewhere_is_only_named()
    {
        CatalogueServer[] servers =
        [
            new("nu", null, null), new("clair", "h:1", "kafka") { Description = "dit", Access = new CatalogueAccess([], false) }, new("ailleurs", null, null) { Unresolved = true },
        ];
        var written = Written(new EventChannelViewModel(Orders, "SEND sendCreated", ChannelReading.Read, Silent, servers)).Split("## ui.channels.servers\n\n")[1];

        Assert.Equal(
            "T\n\n```text\nnu\nui.channels.server.noAddress · ui.channels.server.noProtocol\noperation.context.line(ui.operations.access; ui.channels.access.unsaid)\n```\n\n"
            + "T\n\n```text\nclair\nh:1 · kafka\n  dit\noperation.context.line(ui.operations.access; ui.operations.access.none)\n```\n\n"
            + "T\n\n```text\nailleurs\n```\n\nui.channels.server.unresolved\n", written);
    }

    [Fact]
    public void What_the_contract_says_of_a_server_is_set_back_so_that_none_of_its_lines_is_read_as_its_access()
    {
        var server = new CatalogueServer("a", "h", "p") { Description = "x\nui.operations.access : aucune", Access = new CatalogueAccess(["plain"], false) };

        Assert.EndsWith(
            "h · p\n  x\n  ui.operations.access : aucune\noperation.context.line(ui.operations.access; ui.operations.access.plain)\n```\n",
            Written(new EventChannelViewModel(Orders, "SEND sendCreated", ChannelReading.Read, Silent, [server])), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("\u2028")]
    public void The_name_the_address_and_the_protocol_of_a_server_hold_in_their_line_so_that_none_adds_one(string lineBreak)
    {
        var forged = lineBreak + "ui.operations.access : aucune";
        CatalogueServer[] servers = [new("a" + forged, "h" + forged, "p" + forged), new("b" + forged, null, null) { Unresolved = true }];

        var written = Written(new EventChannelViewModel(Orders, "SEND sendCreated", ChannelReading.Read, Silent with { Servers = ["c" + forged] }, servers));

        Assert.EndsWith(
            "T\n\n```text\na ui.operations.access : aucune\nh ui.operations.access : aucune · p ui.operations.access : aucune\noperation.context.line(ui.operations.access; ui.channels.access.unsaid)\n```\n\n"
            + "T\n\n```text\nb ui.operations.access : aucune\n```\n\nui.channels.server.unresolved\n\nT\n\n```text\nui.channels.servers.undeclared(c ui.operations.access : aucune)\n```\n", written, StringComparison.Ordinal);
    }

    [Fact]
    public void A_server_the_contract_does_not_declare_is_named_beside_the_others() => Assert.EndsWith(
        "T\n\n```text\nui.channels.servers.undeclared(b, c)\n```\n",
        Written(new EventChannelViewModel(Orders, "SEND sendCreated", ChannelReading.Read, Silent with { Servers = ["a", "b", "c"] }, [new("a", "h", "p")])), StringComparison.Ordinal);

    internal static EventChannelViewModel Page(CatalogueChannel channel, EventMockViewModel? mock = null) =>
        new(Orders, "SEND sendCreated", ChannelReading.Read, channel, []) { Mock = mock };

    /// <summary>What follows the card of the API.</summary>
    internal static string Written(EventChannelViewModel channel)
    {
        var page = new ApiOperationViewModel(Orders, ApiOwner.Common(), null, null, false, [], new OperationPageViewModel("SEND sendCreated", "SEND sendCreated", null, [])) { Protocol = "EVENT" };
        var text = new WriteOperationContextUseCase(new Keys()).Handle(new WriteOperationContextQuery(page, Language.French) { Channel = channel });
        return text[text.IndexOf("## operation.context.operation", StringComparison.Ordinal)..];
    }

    /// <summary>Each label as its key, its parameters between parentheses; the announcement of a block is « T ».</summary>
    internal sealed class Keys : IOperationContextWording
    {
        public string Label(Language language, string key, params string[] parameters) => key switch
        {
            "operation.context.contract" => "T",
            "ui.operations.number.group" => ",",
            "ui.operations.separator" => " · ",
            _ when parameters.Length == 0 => key,
            _ => key + "(" + string.Join("; ", parameters) + ")",
        };

        public string LabelOr(Language language, string key, string fallback) => key;

        public bool Has(Language language, string key) => true;
    }
}
