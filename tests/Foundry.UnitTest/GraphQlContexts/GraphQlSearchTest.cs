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
        Assert.Equal(["Film", "By", "Person", "Lang", "Un film"], names.Words);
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
        Assert.Equal(SearchAllowance.MostOfAnOperation, NamesOf($"type Query {{ film: Film }} type Film {{ {Sdl.Many(SearchAllowance.MostOfAnOperation + 1, field => $"f{field}: Int")} }}").Fields.Count);

    [Fact]
    public void The_operations_of_an_API_share_a_bounded_number_of_names_and_all_keep_their_words()
    {
        const int Count = (SearchAllowance.MostNames / SearchAllowance.MostOfAnOperation) + 25;
        var names = AllNamesOf($"type Query {{ {Sdl.Many(Count, query => $"\"dit {query}\" q{query}: Film")} }} type Film {{ {Sdl.Many(SearchAllowance.MostOfAnOperation, field => $"f{field}: Int")} }}");

        Assert.All(names, one => Assert.Equal(SearchAllowance.MostNames / Count, one.Fields.Count));
        Assert.Equal(["Film", "dit 124"], names[^1].Words);
    }

    [Fact]
    public void Every_operation_keeps_its_arguments_and_the_fields_of_its_type_before_any_field_these_open()
    {
        var names = AllNamesOf($"type Query {{ {Sdl.Many(400, query => $"q{query}(by: By): Film")} }} input By {{ lang: Int }} type Film {{ suite: Suite titre: Int }} type Suite {{ {Sdl.Many(150, field => $"f{field}: Int")} }}");

        Assert.All(names, one => Assert.Equal(["by", "suite", "titre", "by.lang", "suite.f0"], one.Fields.Take(5)));
        Assert.Equal(SearchAllowance.MostNames, names.Sum(one => one.Fields.Count));
    }

    [Fact]
    public void An_operation_shares_its_bounded_number_of_names_between_its_own_and_those_they_open()
    {
        var names = NamesOf($"type Query {{ film({Sdl.Many(400, argument => $"a{argument}: Int")}): Film }} type Film {{ s: Suite }} type Suite {{ {Sdl.Many(150, field => $"f{field}: Int")} }}");

        Assert.Equal(SearchAllowance.MostOfAnOperation, names.Fields.Count);
        Assert.Equal((401, "s.f98"), (names.Fields.Count(name => !name.Contains('.')), names.Fields[^1]));
    }

    [Fact]
    public void The_names_of_an_API_are_bounded_by_their_characters()
    {
        var name = new string('n', 490);
        var names = AllNamesOf($"type Query {{ {Sdl.Many(100, query => $"q{query}: Film")} }} type Film {{ {Sdl.Many(150, field => $"{name}{field}: Int")} }}");

        Assert.All(names, one => Assert.NotEmpty(one.Fields));
        Assert.InRange(names.Sum(one => one.Fields.Sum(field => field.Length + "Int".Length)), SearchAllowance.MostCharacters - 1000, SearchAllowance.MostCharacters);
    }

    [Fact]
    public void A_name_is_taken_down_to_the_last_character_left_and_one_refused_takes_nothing()
    {
        var allowance = new SearchAllowance();

        Assert.True(allowance.Takes(Line(SearchAllowance.MostCharacters - 10)));
        Assert.False(allowance.Takes(Line(5)));
        Assert.True(allowance.Takes(Line(4)));
        Assert.False(allowance.Takes(Line(0)));
    }

    [Fact]
    public void An_operation_served_twice_is_read_once_and_found_twice()
    {
        CatalogueOperation[] served = [new("QUERY film", null, "a", []), new("QUERY film", null, "b", [])];

        Assert.All(served.SearchableBy(Sdl.Kept("type Query { film: Film } type Film { title: String }")), operation => Assert.Equal(["title"], operation.Carried.Fields));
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
        var fields = Enumerable.Range(0, 100).Select(field => Field("f" + field, "Int")).ToValueList();
        var types = new GraphQlTypes([new GraphQlType(new("Film", GraphQlKind.Output), new(fields, []))]);
        var rows = new GraphQlRowsOfOperations(types);

        var (first, second) = (rows.Of(Field("a", "Film")).ToList(), rows.Of(Field("b", "[Film!]")).ToList());

        Assert.Equal(100, first.Count);
        Assert.All(first.Zip(second), pair => Assert.Same(pair.First, pair.Second));
    }

    /// <summary>A line of this name, whose type takes three characters.</summary>
    private static SearchedLine Line(int length) => new(new string('n', length), "Int");

    private static SearchedNames NamesOf(string schema) => AllNamesOf(schema)[0];

    private static IReadOnlyList<SearchedNames> AllNamesOf(string schema)
    {
        var read = Sdl.Of(schema);
        return new GraphQlSearch(read.Types).NamesOf([.. read.Operations()]);
    }

    private static GraphQlField Field(string name, string type) => new(new(name, new(type)), new([], GraphQlMeaning.None));
}
