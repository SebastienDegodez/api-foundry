using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.UnitTest.Authorization;

namespace Foundry.UnitTest.ChannelContexts;

/// <summary>What the scenarios do not tell apart: which values are open to an agent, what finds a channel, and what lists the channels of an API.</summary>
public sealed class ChannelContextRulesTest
{
    private static readonly ApiIdentity Orders = ApiIdentity.Of("orders-events", "1.0.0");
    private static readonly ExampleOfOperation Paid = new(new OperationKey("SEND a"), "payée");
    private static readonly CatalogueFieldRules NoRule = new([], null, null, null, null, null, null, null);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_example_Foundry_never_delivered_is_open_as_the_reader_says(bool otherwise) =>
        Assert.Equal(otherwise, ApiExamples.Of([Delivered(new(new OperationKey("SEND a"), "vide"), "dictionary")]).AreReadableByAgents(Paid, otherwise));

    [Fact]
    public void An_example_delivered_is_open_when_all_kept_of_it_is()
    {
        Assert.True(ApiExamples.Of([Delivered(Paid, "contract"), Delivered(Paid, "technique")]).AreReadableByAgents(Paid, otherwise: false));
        Assert.False(ApiExamples.Of([Delivered(Paid, "contract"), Delivered(Paid, "traffic")]).AreReadableByAgents(Paid, otherwise: true));
    }

    [Fact]
    public void An_example_the_team_rule_accepted_is_never_open_even_beside_one_a_person_reviewed()
    {
        Assert.False(ApiExamples.Of([Delivered(Paid, "contract", null)]).AreReadableByAgents(Paid, otherwise: true));
        Assert.False(ApiExamples.Of([Delivered(Paid, "contract"), Delivered(Paid, "contract", null)]).AreReadableByAgents(Paid, otherwise: true));
    }

    [Fact]
    public void No_example_is_open_while_a_delivery_could_not_be_read_since_it_may_be_a_later_one_of_it()
    {
        var inPart = ApiExamples.Of([Delivered(Paid, "contract")]) with { ReadWhole = false };

        Assert.False(inPart.AreReadableByAgents(Paid, otherwise: true));
        Assert.False(inPart.AreReadableByAgents(new(Paid.Operation, "jamais livrée"), otherwise: true));
    }

    [Theory]
    [InlineData(true, "contract", true)]
    [InlineData(true, "dictionary", false)]
    [InlineData(false, "contract", false)]
    public void A_reviewed_example_of_a_REST_API_follows_the_same_rule(bool readWhole, string origin, bool readable)
    {
        var delivered = Delivered(Paid, origin);
        var reviewed = delivered with { Trace = delivered.Trace with { Proof = new(new ExampleEndorsement(new ExampleReviewer("Inès", DateTimeOffset.UnixEpoch), DateTimeOffset.UnixEpoch), null) } };

        var examples = OperationExamplesViewModel.Of(ApiExamples.Of([reviewed]) with { ReadWhole = readWhole }, Paid.Operation, []);

        Assert.Equal(readable, Assert.Single(examples.Reviewed).ReadableByAgents);
    }

    [Fact]
    public void An_operation_is_found_by_its_messages_and_its_group_and_each_of_its_fields_by_itself()
    {
        var index = CatalogueIndex.Of([new SearchableApi(new ApiLabel(Orders), [new SearchableOperation(new OperationLabel("SEND a", "ventes"), new SearchedNames(["amount"], ["OrderPaid", "Commande payée"]))])]);

        Assert.All(["order paid", "commande payee", "ventes"], text => Assert.Equal(new OperationHit("SEND a"), Assert.Single(index.Find(SearchWords.Of(text)).Shown).Spot));
        Assert.Equal(new FieldHit("SEND a", "amount"), Assert.Single(index.Find(SearchWords.Of("amount")).Shown).Spot);
    }

    [Fact]
    public void A_channel_is_searched_by_the_names_its_page_shows_each_once()
    {
        var message = new CatalogueMessage("Paid", new(true, null, [Field("[].id"), Field("region")])) { Title = "Payée", Headers = new(true, null, [Field("trace"), Field("id")]) };
        var channels = new CatalogueChannels(true, [new("SEND b", null, null, [], []), new("SEND a", null, null, [Field("region")], [message, new(null, new(true, null, []))])], []);

        var searched = Assert.Single(new[] { new CatalogueOperation("SEND a", null, "ventes", []) }.Searchable(channels));

        Assert.Equal(["region", "id", "trace"], searched.Carried.Fields);
        Assert.Equal(["Paid", "Payée"], searched.Carried.Words);
        Assert.Equal(new OperationLabel("SEND a", "ventes"), searched.Label);
    }

    [Fact]
    public void A_channel_the_contract_does_not_describe_or_not_yet_known_is_searched_by_its_name_alone()
    {
        CatalogueOperation[] operations = [new("SEND a", null, null, [])];

        Assert.All([Assert.Single(operations.Searchable(null)), Assert.Single(operations.Searchable(CatalogueChannels.Unreadable))], searched => Assert.Equal((0, 0), (searched.Carried.Fields.Count, searched.Carried.Words.Count)));
    }

    [Fact]
    public void Of_two_channels_of_the_same_operation_the_first_is_searched_shown_and_written()
    {
        CatalogueChannel Of(string message) => new("SEND a", null, null, [], [new(message, new(true, null, []))]);
        var channels = new CatalogueChannels(true, [Of("Premier"), Of("Second")], []);
        var page = new ApiOperationViewModel(Orders, ApiOwner.Of([new TeamSpaceId("payments-team")]), null, null, false, [new("SEND a", "SEND a", null, [])], null) { Protocol = "EVENT" };

        var written = Context(page, [.. channels.Channels.Select(channel => new EventChannelViewModel(Orders, "SEND a", ChannelReading.Read, channel, []))]);

        Assert.Equal(["Premier"], Assert.Single(new[] { new CatalogueOperation("SEND a", null, null, []) }.Searchable(channels)).Carried.Words);
        Assert.Equal("Premier", Assert.Single(EventChannelViewModel.Of(Orders, "SEND a", channels).Channel!.Messages).Name);
        Assert.Contains("ui.channels.message; Premier", written, StringComparison.Ordinal);
        Assert.DoesNotContain("Second", written, StringComparison.Ordinal);
    }

    [Fact]
    public void The_channels_are_read_once_however_many_operations_ask_for_theirs()
    {
        string[] names = [.. Enumerable.Range(0, 50).Select(number => "SEND " + number)];
        var kept = new ReadCounted<CatalogueChannel>([.. names.Select(name => new CatalogueChannel(name, null, null, [], []))]);
        var channels = new CatalogueChannels(true, kept, []);
        var pages = new ReadCounted<EventChannelViewModel>(EventChannelViewModel.OfEach(Orders, names, channels));
        Assert.Equal(1, kept.Readings);

        names.Select(name => new CatalogueOperation(name, null, null, [])).ToList().Searchable(channels);
        Assert.Equal(2, kept.Readings);

        Context(new ApiOperationViewModel(Orders, ApiOwner.Of([new TeamSpaceId("payments-team")]), null, null, false, [.. names.Select(name => new OperationOutlineViewModel(name, name, null, []))], null) { Protocol = "EVENT" }, pages);
        Assert.Equal(1, pages.Readings);
    }

    [Fact]
    public async Task The_channels_of_an_API_follow_its_operations_those_not_described_included()
    {
        var channels = await ChannelsAsync(ApiProtocol.Events, Orders.Name);

        Assert.Equal([("SEND b", ChannelReading.Undescribed), ("SEND a", ChannelReading.Read)], channels.Select(channel => (channel.Operation, channel.Reading)));
        Assert.All(channels, channel => Assert.Equal(Orders, channel.Api));
    }

    [Fact]
    public async Task An_API_of_another_protocol_has_no_channel_and_an_unknown_one_is_refused()
    {
        Assert.Empty(await ChannelsAsync(ApiProtocol.Rest, Orders.Name));
        await Assert.ThrowsAsync<ApiNotInCatalogueException>(() => ChannelsAsync(ApiProtocol.Events, new ApiName("inconnue")));
    }

    [Fact]
    public async Task An_API_whose_operations_were_never_kept_has_no_channel() => Assert.Empty(await ChannelsAsync(ApiProtocol.Events, Orders.Name, kept: false));

    [Fact]
    public void The_context_of_an_API_gives_each_channel_its_own_messages_and_a_REST_API_its_usual_addresses()
    {
        var page = new ApiOperationViewModel(Orders, ApiOwner.Of([new TeamSpaceId("payments-team")]), null, null, false, [new("SEND b", "SEND b", null, []), new("SEND a", "SEND a", null, [])], null) { Protocol = "EVENT" };
        EventChannelViewModel[] channels =
        [
            new(Orders, "SEND a", ChannelReading.Read, new("SEND a", "sends", null, [], [new(null, new(true, null, [])), new("Paid", new(true, null, []))]), []),
            new(Orders, "SEND b", ChannelReading.TooLarge, null, []),
        ];

        Assert.EndsWith(
            "```text\nSEND b\n```\n\nui.channels.reading.tooLarge\n\n[api.context.operation](/api/portal/apis/orders-events/context.md?operation=SEND%20b)\n\n"
            + "T\n\n```text\nSEND a\noperation.context.line(ui.channels.message; ui.channels.message.unnamed(1))\noperation.context.line(ui.channels.message; Paid)\n```\n\n"
            + "operation.context.line(ui.channels.direction; ui.channels.direction.sends)\n\n[api.context.operation](/api/portal/apis/orders-events/context.md?operation=SEND%20a)\n",
            Context(page, channels), StringComparison.Ordinal);
        Assert.EndsWith("```text\nSEND a\n```\n\n[api.context.operation](/api/portal/apis/orders-events/operations/SEND%20a/context.md)\n", Context(page with { Protocol = "REST" }, []), StringComparison.Ordinal);
    }

    private static string Context(ApiOperationViewModel page, IReadOnlyList<EventChannelViewModel> channels) =>
        new WriteApiContextUseCase(new LabelKeys()).Handle(new WriteApiContextQuery(new CatalogueViewModel([]) { Protocols = ApiProtocols.Known }, page, Language.French) { Channels = channels });

    private static CatalogueField Field(string name) => new(name, "payload", new CatalogueFieldType("string", null, null, null), false, NoRule);

    private static DeliveredApiExample Delivered(ExampleOfOperation example, string origin) => Delivered(example, origin, new ExampleReviewer("Inès", DateTimeOffset.UnixEpoch));

    private static DeliveredApiExample Delivered(ExampleOfOperation example, string origin, ExampleReviewer? reviewer) => new(
        example, new ExampleTrace(new ExampleMaking(new ExampleAnswer("nominal", null), new ValueList<string>([origin])), new ExampleProof(new ExampleEndorsement(reviewer, DateTimeOffset.UnixEpoch), null)));

    private static async Task<IReadOnlyList<EventChannelViewModel>> ChannelsAsync(ApiProtocol protocol, ApiName asked, bool kept = true)
    {
        var directory = Directory.CreateTempSubdirectory("foundry-list-channels-").FullName;
        try
        {
            var operations = new FileApiOperationsStore(directory);
            if (kept)
            {
                var described = new CatalogueOperationDescription([new("SEND b", null, null, []), new("SEND a", null, null, [])]) { Channels = new CatalogueChannels(true, [new("SEND a", "sends", "a", [], [])], []) };
                await operations.WriteAsync(Orders, described, new OperationsTraffic(DateTimeOffset.UnixEpoch, []), [], TestContext.Current.CancellationToken);
            }

            return await new ListEventChannelsUseCase(new Kept(protocol), operations, operations, SignedInUser.MemberOf("checkout-team"))
                .HandleAsync(new ListEventChannelsQuery(asked), TestContext.Current.CancellationToken);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>A list that counts how many times it is read through.</summary>
    private sealed class ReadCounted<T>(IReadOnlyList<T> items) : IReadOnlyList<T>
    {
        public int Readings { get; private set; }

        public int Count => items.Count;

        public T this[int index] => items[index];

        public IEnumerator<T> GetEnumerator()
        {
            Readings++;
            return items.GetEnumerator();
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private sealed class Kept(ApiProtocol protocol) : IKeptCatalogueGateway
    {
        public Task<InternalCatalogue?> ReadAsync(CancellationToken cancellationToken) => Task.FromResult<InternalCatalogue?>(InternalCatalogue.Of(
            CatalogueEntries.MostRecentOf([new CatalogueEntry(new ServedApi(Orders, protocol), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(DateTimeOffset.UnixEpoch)))]),
            new CataloguePass(new CatalogueTimeline(DateTimeOffset.UnixEpoch, VersionsInForce.Of([Orders], [])), ProposedVersions.Of(VersionComparisons.None))));

        public Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken) => Task.FromResult(PrivateApis.Of([]));
    }
}
