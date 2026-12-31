using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.GrpcContexts;

/// <summary>What the scenarios do not tell apart: by which names and words a method of a gRPC service is found, how many, and which service is found by its own words.</summary>
public sealed class GrpcSearchTest
{
    private static readonly GrpcServiceName Things = new("acme.v1.Things");

    [Fact]
    public void A_method_carries_the_fields_of_both_messages_then_those_these_lead_to_each_once_then_its_types_and_its_description()
    {
        var names = Assert.Single(NamesOf(
            [Method("Get", "A", "B") with { Description = "Un film" }],
            Message("A", ("id", "string"), ("next", ".acme.v1.C")),
            Message("B", ("id", "string"), ("kind", ".acme.v1.Kind"), ("at", ".google.protobuf.Timestamp"), ("lost", ".other.Lost")),
            Message("C", ("deep", "int32"), ("back", ".acme.v1.A"))));

        Assert.Equal(["id", "next", "kind", "at", "lost", "deep", "back"], names.Fields);
        Assert.Equal(["A", "B", "C", "Kind", "other.Lost", "Un film"], names.Words);
    }

    [Fact]
    public void The_methods_to_search_are_required() =>
        Assert.Throws<ArgumentNullException>("methods", () => new GrpcSearch(Things, new GrpcTypes([], [])).NamesOf(null!));

    [Fact]
    public void A_method_of_types_Google_gives_carries_neither_field_nor_word()
    {
        var names = Assert.Single(NamesOf([new("Ping", ".google.protobuf.Empty", ".google.protobuf.Empty")]));

        Assert.Equal((0, 0), (names.Fields.Count, names.Words.Count));
    }

    [Fact]
    public void As_many_messages_as_its_page_shows_are_read()
    {
        var names = Assert.Single(NamesOf([Method("Get", "M0", "M0")], [.. Enumerable.Range(0, 22).Select(rank => Message("M" + rank, ("f" + rank, ".acme.v1.M" + (rank + 1))))]));

        Assert.Equal(Enumerable.Range(0, 20).Select(rank => "f" + rank), names.Fields);
    }

    [Fact]
    public void A_method_carries_a_bounded_number_of_names() => Assert.Equal(
        SearchAllowance.MostOfAnOperation,
        Assert.Single(NamesOf([Method("Get", "A", "A")], Message("A", Many("f", SearchAllowance.MostOfAnOperation + 1)))).Fields.Count);

    [Fact]
    public void Every_method_keeps_the_fields_of_its_two_messages_before_any_field_these_open()
    {
        var names = NamesOf(
            [.. Enumerable.Range(0, 400).Select(rank => Method("Get" + rank, "A", "B"))],
            Message("A", ("a", ".acme.v1.C")), Message("B", ("b", "string")), Message("C", Many("f", 180)));

        Assert.All(names, one => Assert.Equal(["a", "b", "f0"], one.Fields.Take(3)));
        Assert.Equal(SearchAllowance.MostNames, names.Sum(one => one.Fields.Count));
    }

    [Fact]
    public void The_names_of_a_service_are_bounded_by_their_characters()
    {
        var name = new string('n', 490);
        var names = NamesOf([.. Enumerable.Range(0, 100).Select(rank => Method("Get" + rank, "A", "A"))], Message("A", Many(name, 150)));

        Assert.All(names, one => Assert.NotEmpty(one.Fields));
        Assert.InRange(names.Sum(one => one.Fields.Sum(field => field.Length)), SearchAllowance.MostCharacters - 1_000, SearchAllowance.MostCharacters);
    }

    [Theory]
    [InlineData(200, 1, SearchAllowance.MostNames)]
    [InlineData(4, 1_000, SearchAllowance.MostCharacters / 1_000)]
    public void Nothing_more_is_read_once_the_names_or_their_characters_are_spent(int methods, int characters, int most)
    {
        var read = 0;
        IEnumerable<SearchedLine> Counted()
        {
            while (true)
            {
                read++;
                yield return new(new string('n', characters), string.Empty);
            }
        }

        var kept = new SearchAllowance().Shared([.. Enumerable.Range(0, methods).Select(_ => new SearchedLines(Counted(), Counted()))]);

        Assert.Equal((most, most), (read, kept.Sum(lines => lines.Count)));
    }

    [Fact]
    public void A_type_many_fields_name_is_looked_for_once()
    {
        var messages = new[] { Message("A", [.. Many("f", 1_000), ("b", ".acme.v1.B"), ("again", ".acme.v1.B")]), Message("B", [.. Many("g", 1_000), ("back", ".acme.v1.A")]) };
        var types = new GrpcTypes(messages.Select(message => message.ToMessage()), []);
        var sought = new List<string>();
        GrpcMessage? Sought(string type)
        {
            sought.Add(type);
            return types.Message(type);
        }

        Assert.Equal([".acme.v1.A", ".acme.v1.B"], GrpcMessages.AllReached(Sought, ".acme.v1.A").Select(message => message.Name()));
        Assert.Equal([".acme.v1.A", "string", ".acme.v1.B"], sought);
    }

    [Fact]
    public void Only_what_Microcks_serves_is_searched_and_by_its_name_alone_without_contract()
    {
        CatalogueOperation[] served = [new("Get", null, "films", []), new("Get", null, "autres", []), new("Autre", null, null, [])];
        var kept = new CatalogueGrpc(true, [Method("Get", "A", "A"), Method("Reste", "A", "A")], [Message("A", ("id", "string"))], []);

        var found = served.SearchableBy(Things, kept);
        var unknown = served.SearchableBy(Things, null);

        Assert.Equal([new OperationLabel("Get", "films"), new OperationLabel("Get", "autres"), new OperationLabel("Autre", null)], found.Select(operation => operation.Label));
        Assert.Equal([1, 1, 0], found.Select(operation => operation.Carried.Fields.Count));
        Assert.All(unknown, operation => Assert.Equal((0, 0), (operation.Carried.Fields.Count, operation.Carried.Words.Count)));
    }

    [Fact]
    public void An_API_is_found_by_its_teams_and_what_its_contract_says_of_it_and_by_its_name_alone_when_no_team_owns_it()
    {
        static SearchableApi Of(ApiOwner owner) => new(
            new CatalogueEntry(new ServedApi(ApiIdentity.Of("acme.v1.Things", "v1"), ApiProtocol.Grpc), new ApiImport(owner, new ImportDate(null))), new SearchableContents([], []), ["Des choses"]);

        Assert.Equal(["films-team", "Des choses"], Of(ApiOwner.Of([new TeamSpaceId("films-team")])).Label.AlsoFoundBy);
        Assert.Empty(Of(ApiOwner.Common()).Label.AlsoFoundBy);
    }

    private static IReadOnlyList<SearchedNames> NamesOf(IReadOnlyList<CatalogueGrpcMethod> methods, params CatalogueGrpcMessage[] messages) =>
        new GrpcSearch(Things, new GrpcTypes(messages.Select(message => message.ToMessage()), [])).NamesOf([.. methods.Select(method => method.ToMethod())]);

    private static CatalogueGrpcMethod Method(string name, string sent, string received) => new(name, ".acme.v1." + sent, ".acme.v1." + received);

    private static CatalogueGrpcMessage Message(string name, params (string Name, string Type)[] fields) =>
        new(".acme.v1." + name, [.. fields.Select((field, rank) => new CatalogueGrpcField(field.Name, rank + 1, field.Type, "singular"))]);

    private static (string Name, string Type)[] Many(string name, int count) => [.. Enumerable.Range(0, count).Select(rank => (name + rank, "string"))];
}
