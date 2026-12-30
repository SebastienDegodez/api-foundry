using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.UnitTest.GraphQlOperations;

namespace Foundry.UnitTest.GraphQlContexts;

/// <summary>What the scenarios do not tell apart: by which names and words an operation of a GraphQL API is found, how many, and that its schema is read once.</summary>
public sealed class GraphQlSearchTest
{
    [Fact]
    public void An_operation_carries_its_arguments_then_its_fields_each_once_its_types_then_its_description()
    {
        var names = NamesOf("""
            type Query { "Un film" film(id: ID, by: By): Film }
            input By { lang: Lang }
            enum Lang { FR }
            type Film { id: ID by: Person }
            type Person { name: String }
            """);

        Assert.Equal(["id", "by", "by.lang", "by.name"], names.Fields);
        Assert.Equal(["Film", "By", "Lang", "Person", "Un film"], names.Words);
    }

    [Fact]
    public void One_that_gives_one_of_several_types_carries_the_fields_of_each()
    {
        var names = NamesOf("type Query { film: Either } union Either = A | B type A { one: Int } type B { two: Int }");

        Assert.Equal(["one", "two"], names.Fields);
        Assert.Equal(["Either"], names.Words);
    }

    [Fact]
    public void As_many_types_as_its_page_offers_are_read()
    {
        var names = NamesOf($"type Query {{ film: Either }} union Either = {string.Join(" | ", Enumerable.Range(0, 21).Select(type => "T" + type))}\n" + Sdl.Many(21, type => $"type T{type} {{ f{type}: Int }}"));

        Assert.Equal(Enumerable.Range(0, 20).Select(field => "f" + field), names.Fields);
    }

    [Theory]
    [InlineData("String")]
    [InlineData("Inconnu")]
    public void One_that_gives_a_value_or_a_type_the_schema_does_not_declare_carries_no_field(string type)
    {
        var names = NamesOf($"type Query {{ film: {type} }}");

        Assert.Empty(names.Fields);
        Assert.Equal(type == "String" ? [] : [type], names.Words);
    }

    [Fact]
    public void An_operation_carries_a_bounded_number_of_names() =>
        Assert.Equal(GraphQlSearch.MostOfAnOperation, NamesOf($"type Query {{ film: Film }} type Film {{ {Sdl.Many(GraphQlSearch.MostOfAnOperation + 1, field => $"f{field}: Int")} }}").Fields.Count);

    [Fact]
    public void The_operations_of_an_API_carry_a_bounded_number_of_names_and_those_beyond_keep_their_words()
    {
        const int Full = GraphQlSearch.MostOfAnApi / GraphQlSearch.MostOfAnOperation;
        var schema = Sdl.Of($"type Query {{ {Sdl.Many(Full + 2, query => $"\"dit {query}\" q{query}: Film")} }} type Film {{ {Sdl.Many(GraphQlSearch.MostOfAnOperation, field => $"f{field}: Int")} }}");
        var search = new GraphQlSearch(schema.Types);

        var names = schema.Operations().Select(search.NamesOf).ToList();

        Assert.All(names.Take(Full), one => Assert.Equal(GraphQlSearch.MostOfAnOperation, one.Fields.Count));
        Assert.All(names.Skip(Full), one => Assert.Empty(one.Fields));
        Assert.Equal(["Film", "dit 101"], names[^1].Words);
    }

    [Fact]
    public void Only_what_Microcks_serves_is_searched_with_its_group_and_by_its_name_alone_without_schema()
    {
        CatalogueOperation[] served = [new("QUERY film", null, "cinéma", []), new("QUERY autre", null, null, [])];

        var found = served.SearchableBy(Sdl.Kept("type Query { film: Film reste: Int } type Film { title: String }"));
        var unknown = served.SearchableBy(null);

        Assert.Equal([new OperationLabel("QUERY film", "cinéma"), new OperationLabel("QUERY autre", null)], found.Select(operation => operation.Label));
        Assert.Equal(["title"], found[0].Carried.Fields);
        Assert.Empty(found[1].Carried.Fields);
        Assert.Equal(["QUERY film", "QUERY autre"], unknown.Select(operation => operation.Name));
        Assert.All(unknown, operation => Assert.Equal((0, 0), (operation.Carried.Fields.Count, operation.Carried.Words.Count)));
    }

    [Fact]
    public void A_type_many_operations_give_is_read_once()
    {
        var fields = Enumerable.Range(0, 100).Select(field => GraphQlField.Of("f" + field, "Int")).ToValueList();
        var types = new GraphQlTypes([new GraphQlType(new("Film", GraphQlKind.Output), new(fields, []))]);
        var rows = new GraphQlRowsOfOperations(types);

        var (first, second) = (rows.Of(GraphQlField.Of("a", "Film")).ToList(), rows.Of(GraphQlField.Of("b", "[Film!]")).ToList());

        Assert.Equal(100, first.Count);
        Assert.All(first.Zip(second), pair => Assert.Same(pair.First, pair.Second));
    }

    private static SearchedNames NamesOf(string schema)
    {
        var read = Sdl.Of(schema);
        return new GraphQlSearch(read.Types).NamesOf(read.Operations().First());
    }
}
