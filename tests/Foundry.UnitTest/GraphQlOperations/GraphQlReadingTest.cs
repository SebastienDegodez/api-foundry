using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.UnitTest.GraphQlOperations;

/// <summary>What a person reads of an operation: which fields are opened in place, which types they choose among, and what is left out.</summary>
public sealed class GraphQlReadingTest
{
    [Fact]
    public void The_fields_of_three_levels_are_opened_and_the_type_of_the_next_is_read_apart()
    {
        var detail = Sdl.Detail("type Query { film: A } type A { b: B } type B { c: [C] } type C { d: D } type D { e: String }");

        Assert.Equal(["A", "D"], detail.Types.Choices.Select(type => type.Name));
        Assert.Equal("b b.c b.c[].d", Sdl.Lines(detail.Types.Choices[0].Fields));
        Assert.Equal("e", Sdl.Lines(detail.Types.Choices[1].Fields));
    }

    [Fact]
    public void A_type_already_opened_is_not_offered_again()
    {
        var detail = Sdl.Detail("type Query { film: A } type A { b: B, a: A } type B { b: B, a: A }");

        Assert.Equal(["A"], detail.Types.Choices.Select(type => type.Name));
        Assert.Equal("b b.b b.a a", Sdl.Lines(detail.Types.Choices[0].Fields));
    }

    [Fact]
    public void A_union_or_an_interface_a_field_gives_is_read_apart_with_the_types_it_stands_for()
    {
        var detail = Sdl.Detail("type Query { film: A } type A { u: U, i: I, e: E } union U = B | C type B { x: Int } type C { y: Int } interface I { z: Int } type D implements I { z: Int } enum E { ONE }");

        Assert.Equal(["A", "B", "C", "I", "D"], detail.Types.Choices.Select(type => type.Name));
        var fields = detail.Types.Choices[0].Fields.Shown;
        Assert.Equal("u i e", Sdl.Lines(detail.Types.Choices[0].Fields));
        Assert.Equal(["B", "C"], fields[0].OneOf);
        Assert.Equal(["D"], fields[1].OneOf);
        Assert.Empty(fields[2].OneOf);
        Assert.Empty(fields[0].Values);
        Assert.Equal(["ONE"], fields[2].Values.Select(value => value.Value));
    }

    [Fact]
    public void An_operation_that_gives_a_value_offers_no_type()
    {
        var detail = Sdl.Detail("type Query { film(a: Int): [Int!]! }");

        Assert.Empty(detail.Types.Choices);
        Assert.Equal(0, detail.Types.LeftOut);
        Assert.Empty(detail.Inputs.Choices);
    }

    [Fact]
    public void An_operation_whose_type_the_schema_does_not_declare_offers_none() =>
        Assert.Equal(("Missing", 0), (Sdl.Detail("type Query { film: Missing }").Result.Type, Sdl.Detail("type Query { film: Missing }").Types.Choices.Count));

    [Fact]
    public void An_input_type_too_deep_is_read_apart()
    {
        var detail = Sdl.Detail("type Query { film(a: A): Int } input A { b: B } input B { c: C, a: A } input C { d: Int }");

        Assert.Equal("a a.b a.b.c a.b.a", Sdl.Lines(detail.Arguments));
        Assert.Equal(["C"], detail.Inputs.Choices.Select(type => type.Name));
    }

    [Theory]
    [InlineData(199, "a a.x0", 0)]
    [InlineData(200, "a", 1)]
    public void Beyond_two_hundred_lines_a_page_opens_a_level_less(int fields, string start, int apart)
    {
        var detail = Sdl.Detail("type Query { film(a: A): Int } input A { " + Sdl.Many(fields, rank => $"x{rank}: Int") + " }");

        Assert.StartsWith(start, Sdl.Lines(detail.Arguments), StringComparison.Ordinal);
        Assert.Equal(fields == 199 ? 200 : 1, detail.Arguments.Shown.Count);
        Assert.Equal(apart, detail.Inputs.Choices.Count);
    }

    [Theory]
    [InlineData(1000, 1000, 0)]
    [InlineData(1003, 1000, 3)]
    public void Beyond_a_thousand_lines_of_one_level_the_others_are_counted(int fields, int shown, int left)
    {
        var fieldsOfFilm = Sdl.Detail("type Query { film: A } type A { " + Sdl.Many(fields, rank => $"x{rank}: Int") + " }").Types.Choices[0].Fields;

        Assert.Equal((shown, left), (fieldsOfFilm.Shown.Count, fieldsOfFilm.LeftOut));
    }

    [Theory]
    [InlineData(20, 20, 0)]
    [InlineData(23, 20, 3)]
    public void Beyond_twenty_types_the_others_are_counted(int members, int shown, int left)
    {
        var types = Sdl.Detail("type Query { film: U } union U = " + string.Join(" | ", Enumerable.Range(0, members).Select(rank => $"T{rank}")) + "\n" + Sdl.Many(members, rank => $"type T{rank} {{ x: Int }}")).Types;

        Assert.Equal((shown, left), (types.Choices.Count, types.LeftOut));
    }

    [Fact]
    public void A_member_the_schema_does_not_declare_is_no_choice() =>
        Assert.Equal(["B"], Sdl.Detail("type Query { film: U } union U = Missing | B type B { x: Int }").Types.Choices.Select(type => type.Name));

    [Fact]
    public void An_operation_that_says_more_than_a_page_holds_is_said_too_large()
    {
        var values = Sdl.Many(3000, rank => $"VALUE_WITH_A_LONG_NAME_{rank}");
        var page = Sdl.Page("type Query { film: A } type A { " + Sdl.Many(200, rank => $"x{rank}: E") + " } enum E { " + values + " }");

        Assert.Equal((GraphQlReading.TooLarge, null), (page.Reading, page.Detail));
    }

    [Fact]
    public void Short_names_count_with_what_wraps_them_in_the_answer()
    {
        var values = Sdl.Many(1500, rank => $"V{rank}");
        var page = Sdl.Page("type Query { film: U } union U = " + string.Join(" | ", Enumerable.Range(0, 20).Select(rank => $"T{rank}"))
            + "\n" + Sdl.Many(20, rank => $"type T{rank} {{ {Sdl.Many(30, field => $"x{field}: E")} }}") + " enum E { " + values + " }");

        Assert.Equal(GraphQlReading.TooLarge, page.Reading);
    }

    [Fact]
    public void A_page_counts_all_it_writes_the_arguments_the_types_apart_and_those_received()
    {
        var sixth = new string('x', 850_000);
        string Schema(string sent, string beside, string received) =>
            "type Query { film(a: A, again: A): R } input A { \"" + sent + "\" b: B } input B { c: C } input C { d: D } input D { e: E again: E } input E { \"" + beside
            + "\" x: Int } type R { s: S again: S } type S { \"" + received + "\" x: Int }";

        Assert.Equal(GraphQlReading.TooLarge, Sdl.Page(Schema(sixth, sixth, sixth)).Reading);
        Assert.Equal(GraphQlReading.Read, Sdl.Page(Schema("-", sixth, sixth)).Reading);
        Assert.Equal(GraphQlReading.Read, Sdl.Page(Schema(sixth, "-", sixth)).Reading);
        Assert.Equal(GraphQlReading.Read, Sdl.Page(Schema(sixth, sixth, "-")).Reading);
    }

    [Theory]
    [InlineData(4_999_842, true)]
    [InlineData(4_999_843, false)]
    public void A_page_holds_five_million_characters(int length, bool fits)
    {
        var types = new GraphQlTypes([]);
        var described = new GraphQlField(new("abc", new("Int")), new([], new("d", new(new string('x', length), "r"))));
        var exchange = GraphQlExchange.Of(types, new GraphQlOperation("QUERY", new(new("film", new("Int")), new([described], GraphQlMeaning.None))));

        Assert.Equal(fits, exchange.FitsAPage(types));
    }

    [Fact]
    public void What_a_page_writes_of_a_line_counts_its_trail_its_arguments_what_its_type_stands_for_and_what_wraps_them()
    {
        var types = Sdl.Of("type Query { film: A } type A { b(cc: Int = 10): E } enum E { ONE THREE }").Types;
        var line = new GraphQlRow(new([], "ab."), types.Named("A")!.Fields()[0]);

        Assert.Equal(150 + 3 + 2 + (7 + 8) + (3 + 51) + (5 + 51), line.Weight(types));
        Assert.Equal(line.Weight(types), line.Weight(types));
    }

    [Theory]
    [InlineData("union E = One | Three type One { a: Int } type Three { a: Int }", 3 + 3 + 5 + 3)]
    [InlineData("\"seven..\" scalar E", 7)]
    [InlineData("\"seven..\" enum E { \"four\" ONE }", 7 + 3 + 4 + 51)]
    [InlineData("\"not shown\" type E { a: Int }", 0)]
    public void What_a_type_stands_for_counts_with_its_meaning(string type, int weight) =>
        Assert.Equal(weight, Sdl.Of("type Query { film: E } " + type).Types.Named("E")!.Weight());

    [Fact]
    public void A_field_says_the_meaning_of_the_type_of_a_value_alone()
    {
        var fields = Sdl.Detail("type Query { film: A } type A { date: [Date!], b: B, text: String } \"Une date\" scalar Date \"Un B\" type B { x: Int }").Types.Choices[0].Fields.Shown;

        Assert.Equal(["Une date", null, null, null], fields.Select(field => field.TypeDescription));
    }

    [Fact]
    public void The_meaning_of_a_value_is_its_start_when_it_is_long()
    {
        Assert.Null(GraphQlWords.None.Summary());
        Assert.Equal(new string('x', 200), new GraphQlWords(new string('x', 200), null).Summary());
        Assert.Equal(new string('x', 200) + "…", new GraphQlWords(new string('x', 201), null).Summary());
        Assert.Equal(new string('x', 199) + "…", new GraphQlWords(new string('x', 199) + "😀", null).Summary());
        Assert.Equal(new string('x', 198) + "😀…", new GraphQlWords(new string('x', 198) + "😀x", null).Summary());
    }

    [Fact]
    public void The_types_read_count_their_own_description()
    {
        var types = Sdl.Of("type Query { film: A } \"four\" type A { b: Int }").Types;

        Assert.Equal([4, 1 + 3 + 150], GraphQlTypeReadings.OfResult(types, types.Named("Query")!.Fields()[0]).Weights(types));
    }

    [Fact]
    public void A_field_says_whether_it_is_deprecated_even_without_a_reason()
    {
        var fields = Sdl.Detail("type Query { film: A } type A { a: Int @deprecated, b: Int @deprecated(reason: \"lisez c\"), c: Int }").Types.Choices[0].Fields.Shown;

        Assert.Equal(["", "lisez c", null], fields.Select(field => field.Deprecation));
    }

    [Theory]
    [InlineData("QUERY film", "film")]
    [InlineData("film", "film")]
    public void The_name_of_an_operation_is_what_follows_its_verb(string key, string name) => Assert.Equal(name, GraphQlOperation.NameIn(key));
}
