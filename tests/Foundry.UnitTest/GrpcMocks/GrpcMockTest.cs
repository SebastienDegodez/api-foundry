using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Design.Published;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Microcks;
using Microsoft.Extensions.Configuration;

namespace Foundry.UnitTest.GrpcMocks;

/// <summary>The examples of a gRPC method, one rule at a time: the address of the mock, the command each gives, what is kept of them, and what a page says of the mock.</summary>
public sealed class GrpcMockTest
{
    private const string Find = "FindRefund";

    private static readonly ApiIdentity Refunds = ApiIdentity.Of("acme.refunds.v2.RefundService", "v2");
    private static readonly GrpcMockAddress Address = GrpcMockAddress.Given("http://mocks.acme.test:9090")!;
    private static readonly MicrocksAddresses Microcks = new(new Uri("https://mocks.acme.test"), Address);
    private static readonly CatalogueGrpcExample Kept = new("terminé", """{"id":"1"}""", "{}", "itself");
    private static readonly GrpcCallViewModel Call = new("{}", "grpcurl");

    [Theory]
    [InlineData("http://mocks.acme.test:9090", "mocks.acme.test:9090", false)]
    [InlineData("http://mocks.acme.test:9090/", "mocks.acme.test:9090", false)]
    [InlineData("http://localhost", "localhost:80", false)]
    [InlineData("https://grpc.acme.test", "grpc.acme.test:443", true)]
    [InlineData("HTTPS://grpc.acme.test:8443", "grpc.acme.test:8443", true)]
    [InlineData("http://[::1]:9090", "[::1]:9090", false)]
    public void An_address_is_a_host_and_a_port_encrypted_when_it_is_written_in_https(string written, string value, bool encrypted)
    {
        var address = GrpcMockAddress.Given(written)!;

        Assert.Equal((value, encrypted), (address.Value, address.IsEncrypted));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("mocks.acme.test:9090")]
    [InlineData("mocks.acme.test")]
    [InlineData("grpc://mocks.acme.test:9090")]
    [InlineData("http://karim@mocks.acme.test")]
    [InlineData("http://mocks.acme.test/grpc")]
    [InlineData("http://mocks.acme.test?a")]
    [InlineData("http://mocks.acme.test#a")]
    public void Another_text_is_no_address(string? written) => Assert.Null(GrpcMockAddress.Given(written));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void A_setting_left_empty_gives_no_address(string? written) => Assert.Null(GrpcMockSettings.AddressOf(Settings(written)));

    [Fact]
    public void The_address_of_the_setting_is_read_without_the_spaces_around_it() => Assert.Equal(Address, GrpcMockSettings.AddressOf(Settings(" http://mocks.acme.test:9090 ")));

    [Theory]
    [InlineData(GrpcAnswered.Itself, true)]
    [InlineData(GrpcAnswered.Untold, true)]
    [InlineData(GrpcAnswered.Another, false)]
    [InlineData(GrpcAnswered.Failed, false)]
    [InlineData(GrpcAnswered.Unsent, false)]
    public void Only_a_message_the_mock_may_answer_with_its_example_gives_a_command(GrpcAnswered answered, bool given) => Assert.Equal(
        given ? "grpcurl -plaintext \\\n  -d '{\"id\":\"l'\\''été\"}' \\\n  'mocks.acme.test:9090' 'a.B/C'" : null,
        new GrpcExampleCall("""{"id":"l'été"}""", answered).CommandTo(Address, "a.B/C"));

    [Theory]
    [InlineData("https://grpc.acme.test", "grpcurl \\\n  -d '{}' \\\n  'grpc.acme.test:443' 'a.B/C'")]
    [InlineData(null, "grpcurl -plaintext \\\n  -d '{}' \\\n  \"$MOCK_GRPC\" 'a.B/C'")]
    public void A_command_says_whether_its_call_is_encrypted_and_reads_an_unknown_address_of_the_person(string? address, string command) =>
        Assert.Equal(command, new GrpcExampleCall("{}", GrpcAnswered.Itself).CommandTo(GrpcMockAddress.Given(address), "a.B/C"));

    [Theory]
    [InlineData("fields", GrpcDispatch.Fields)]
    [InlineData("same", GrpcDispatch.Same)]
    [InlineData("untold", GrpcDispatch.Untold)]
    [InlineData("tomorrow", GrpcDispatch.Untold)]
    public void A_way_to_choose_is_read_back_by_its_word_and_an_unknown_one_is_not_told(string word, GrpcDispatch dispatch) =>
        Assert.Equal(dispatch, MockOf(new CatalogueGrpcMock(Find, word, []))!.Dispatch);

    [Theory]
    [InlineData("itself", GrpcAnswered.Itself)]
    [InlineData("another", GrpcAnswered.Another)]
    [InlineData("failed", GrpcAnswered.Failed)]
    [InlineData("unsent", GrpcAnswered.Unsent)]
    [InlineData("untold", GrpcAnswered.Untold)]
    [InlineData("tomorrow", GrpcAnswered.Untold)]
    public void An_answer_is_read_back_by_its_word_and_an_unknown_one_is_not_told(string word, GrpcAnswered answered) =>
        Assert.Equal(answered, Assert.Single(MockOf(new CatalogueGrpcMock(Find, "fields", [Kept with { Answered = word }]))!.Examples).Answered);

    [Fact]
    public void An_example_is_shown_as_it_is_kept()
    {
        var mock = MockOf(new CatalogueGrpcMock(Find, "fields", [Kept with { Answered = "another", Response = "inconnu", Error = "NOT_FOUND", Given = "premier" }, Kept]) { Compared = ["id"], LeftOut = 2 })!;

        Assert.Equal((2, "id"), (mock.LeftOut, Assert.Single(mock.Compared)));
        Assert.Equal(new GrpcExampleViewModel("terminé", """{"id":"1"}""", "inconnu", "NOT_FOUND", GrpcAnswered.Another, "premier")
        {
            MicrocksUrl = "https://mocks.acme.test/#/services/acme.refunds.v2.RefundService:v2?operation=FindRefund&exchange=termin%C3%A9",
        }, mock.Examples[0]);
        Assert.Equal("grpcurl -plaintext \\\n  -d '{\"id\":\"1\"}' \\\n  'mocks.acme.test:9090' 'acme.refunds.v2.RefundService/FindRefund'", mock.Examples[1].Command);
    }

    [Fact]
    public void Without_the_console_an_example_has_no_link_and_a_mock_that_compares_nothing_says_so()
    {
        var mock = GrpcMockViewModel.Of(Entry(), Find, Held(new CatalogueGrpcMock(Find, "same", [Kept])), new MicrocksAddresses(null, null))!;

        Assert.Empty(mock.Compared);
        Assert.Null(Assert.Single(mock.Examples).MicrocksUrl);
        Assert.Contains("\"$MOCK_GRPC\"", mock.Examples[0].Command, StringComparison.Ordinal);
    }

    [Fact]
    public void The_mock_of_another_method_says_nothing_of_this_one()
    {
        Assert.Null(MockOf(new CatalogueGrpcMock("findRefund", "same", [Kept])));
        Assert.Null(GrpcMockViewModel.Of(Entry(), Find, CatalogueGrpc.Unreadable, Microcks));
        Assert.Null(GrpcMockViewModel.Of(Entry(), Find, null, Microcks));
    }

    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(1, 0, true)]
    [InlineData(0, 1, true)]
    public void The_call_written_from_the_contract_loses_its_command_only_when_the_mock_holds_no_example(int shown, int leftOut, bool kept)
    {
        var mock = MockOf(new CatalogueGrpcMock(Find, "same", [.. Enumerable.Repeat(Kept, shown)]) { LeftOut = leftOut });

        var page = Page(Call).With(mock);

        Assert.Same(mock, page.Mock);
        Assert.Equal(Call with { Command = kept ? Call.Command : null }, page.Detail!.Call);
    }

    [Fact]
    public void A_page_without_detail_or_without_call_keeps_its_mock()
    {
        var mock = MockOf(new CatalogueGrpcMock(Find, "same", []));
        var unread = (Page(Call) with { Detail = null }).With(mock);

        Assert.Equal((null, mock), (unread.Detail, unread.Mock));
        Assert.Null(Page(null).With(mock).Detail!.Call);
        Assert.Equal((null, Call), (Page(Call).With(null).Mock, Page(Call).With(null).Detail!.Call));
    }

    [Fact]
    public async Task A_Microcks_that_tells_nothing_of_the_examples_leaves_them_unknown() =>
        Assert.Null(await new GrpcOfDesign(new Silent()).MocksOfAsync(Refunds, null, TestContext.Current.CancellationToken));

    [Fact]
    public void Each_choice_and_each_answer_is_kept_by_its_word()
    {
        var kept = PublishedGrpcMocks.Of([
            new(Find, GrpcMockChoice.Fields, [.. Enum.GetValues<GrpcMockAnswer>().Select(answer => new GrpcMockExample("a", "b", "c", answer) { Error = "NOT_FOUND", Given = "d" })]) { Compared = ["id"], LeftOut = 3 },
            new("A", GrpcMockChoice.Same, []), new("B", GrpcMockChoice.Untold, []),
        ]);

        Assert.Equal(["fields", "same", "untold"], kept.Select(mock => mock.Dispatch));
        Assert.Equal((3, "id", null), (kept[0].LeftOut, Assert.Single(kept[0].Compared!), kept[1].Compared));
        Assert.Equal(["itself", "another", "failed", "unsent", "untold"], kept[0].Examples.Select(example => example.Answered));
        Assert.Equal(new CatalogueGrpcExample("a", "b", "c", "itself") { Error = "NOT_FOUND", Given = "d" }, kept[0].Examples[0]);
    }

    [Fact]
    public void An_unknown_word_of_Test_design_is_never_kept()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PublishedGrpcMocks.Of([new(Find, (GrpcMockChoice)9, [])]));
        Assert.Throws<ArgumentOutOfRangeException>(() => PublishedGrpcMocks.Of([new(Find, GrpcMockChoice.Same, [new("a", "", "", (GrpcMockAnswer)9)])]));
    }

    private static IConfiguration Settings(string? address) =>
        new ConfigurationBuilder().AddInMemoryCollection([KeyValuePair.Create("foundry:microcks:grpc-url", address)]).Build();

    private static GrpcMethodViewModel Page(GrpcCallViewModel? call) => new(Refunds, Find, GrpcReading.Read, new GrpcMethodDetailViewModel(null, false, null!, null!, GrpcServing.Whole, call));

    private static CatalogueGrpc Held(CatalogueGrpcMock mock) => CatalogueGrpc.Unreadable with { Mocks = [mock] };

    private static GrpcMockViewModel? MockOf(CatalogueGrpcMock mock) => GrpcMockViewModel.Of(Entry(), Find, Held(mock), Microcks);

    private static CatalogueEntry Entry() => new(new ServedApi(Refunds, new ApiProtocol("GRPC")), new ApiImport(ApiOwner.Of([new TeamSpaceId("payments-team")]), new ImportDate(null)));

    private sealed class Silent : IMicrocksGrpcGateway
    {
        public ValueTask<PublishedGrpcService?> GrpcServiceOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult<PublishedGrpcService?>(null);
    }
}
