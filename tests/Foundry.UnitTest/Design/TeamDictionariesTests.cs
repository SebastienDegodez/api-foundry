using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Rank 3 of PRD §9 (story #55): the typing of a dictionary's text values by the field's schema type, the name match,
/// the order of the dictionaries, the seeded draw and the unused dictionaries of a contract: combinatorial_economy and
/// branch_unreachable_via_AC rows of the test plan. Port of TeamDictionariesTest.java.
/// </summary>
public sealed class TeamDictionariesTests
{
    private static readonly Seed Seed = new("4211");
    private static readonly OperationKey Read = new("GET /pastry/{name}");

    [Theory]
    [InlineData("string", "Paris-Brest", "\"Paris-Brest\"")]
    [InlineData(null, "9.90", "\"9.90\"")]
    [InlineData("number", "9.90", "9.90")]
    [InlineData("number", "-1.5e3", "-1.5e3")]
    [InlineData("integer", "42", "42")]
    [InlineData("boolean", "true", "true")]
    [InlineData("boolean", "false", "false")]
    public void AValueOfTheFieldsTypeIsWrittenAsJson(string? type, string text, string json)
    {
        var value = Dictionaries(new DictionaryFile("d.csv", "field", [text])).ValueOf(Field("field", Scalar(type)));

        Assert.Equal(new ResolvedValue(new ExampleValue(json), ValueOrigin.Dictionary("d.csv")), value);
    }

    [Theory]
    [InlineData("number", "9,90")]
    [InlineData("number", "09.9")]
    [InlineData("number", "1.")]
    [InlineData("integer", "4.2")]
    [InlineData("integer", "01")]
    [InlineData("boolean", "yes")]
    [InlineData("object", "{}")]
    [InlineData("array", "[]")]
    public void ATextThatIsNoValueOfTheFieldsTypeGivesNoValue(string type, string text)
    {
        Assert.Null(Dictionaries(new DictionaryFile("d.csv", "field", [text])).ValueOf(Field("field", Scalar(type))));
    }

    [Fact]
    public void OnlyTheValuesOfTheFieldsTypeAreDrawn()
    {
        var prices = new DictionaryFile("prices.csv", "price", ["cheap", "9.90", "free"]);

        Assert.Equal("9.90", Dictionaries(prices).ValueOf(Field("price", Scalar("number")))!.Value.Json);
    }

    [Fact]
    public void ADictionaryTargetsTheFieldOfTheSameNormalizedName()
    {
        var postalCodes = new DictionaryFile("postal-codes-fr.csv", "postal_code", ["59140"]);

        Assert.NotNull(Dictionaries(postalCodes).ValueOf(Field("postalCode", Scalar("string"))));
        Assert.Null(Dictionaries(postalCodes).ValueOf(Field("postalCity", Scalar("string"))));
    }

    [Theory]
    [InlineData("line0", "LINE-0")]
    [InlineData("line9", "line.9")]
    [InlineData("az", "A-Z")]
    [InlineData("ab", "a/b")]
    [InlineData("ab", "a:b")]
    [InlineData("ab", "a@b")]
    [InlineData("ab", "a[b")]
    [InlineData("ab", "a`b")]
    [InlineData("ab", "a{b")]
    [InlineData("a0z9", "a_0 z_9")]
    public void ADictionaryTargetsAFieldWhoseNameDiffersOnlyByCaseAndByCharactersThatAreNotLettersNorDigits(string target, string field)
    {
        var dictionary = new DictionaryFile("d.csv", target, ["v"]);

        Assert.NotNull(Dictionaries(dictionary).ValueOf(Field(field, Scalar("string"))));
    }

    [Theory]
    [InlineData("line0", "line")]
    [InlineData("line9", "line")]
    [InlineData("linea", "line")]
    [InlineData("linez", "line")]
    public void ADictionaryDoesNotTargetAFieldWhoseNameLacksALetterOrADigitOfIts(string target, string field)
    {
        var dictionary = new DictionaryFile("d.csv", target, ["v"]);

        Assert.Null(Dictionaries(dictionary).ValueOf(Field(field, Scalar("string"))));
    }

    [Fact]
    public void TheFirstDictionaryWithAValueOfTheTypeAnswers()
    {
        var words = new DictionaryFile("a-words.csv", "price", ["cheap"]);
        var prices = new DictionaryFile("b-prices.csv", "price", ["9.90"]);
        var others = new DictionaryFile("c-prices.csv", "price", ["1.10"]);

        Assert.Equal(
            ValueOrigin.Dictionary("b-prices.csv"),
            Dictionaries(words, prices, others).ValueOf(Field("price", Scalar("number")))!.Origin);
    }

    [Fact]
    public void TheSameSeedDrawsTheSameValueAndFieldsDrawApart()
    {
        var names = Enumerable.Range(0, 50).Select(index => "name-" + index).ToList();
        var pastryNames = new DictionaryFile("pastry-names.csv", "name", names);
        var first = Field("name", Scalar("string"));
        var second = new ValueField(Read, ValuePath.RequestBody().Property("name"), "name", Scalar("string"), null);

        Assert.Equal(Dictionaries(pastryNames).ValueOf(first), Dictionaries(pastryNames).ValueOf(first));
        Assert.NotEqual(Dictionaries(pastryNames).ValueOf(first), Dictionaries(pastryNames).ValueOf(second));
        var drawn = Enumerable.Range(0, 200)
            .Select(seed => new TeamDictionaries(new Seed("s" + seed), [pastryNames], new SeededDrawSource())
                .ValueOf(first)!.Value.Json)
            .ToHashSet();
        Assert.True(drawn.Count > 25, "values drawn over 200 seeds: " + drawn.Count);
    }

    [Fact]
    public void TwoDictionariesWithTheSameValuesDrawApart()
    {
        var names = Enumerable.Range(0, 50).Select(index => "name-" + index).ToList();
        var name = Field("name", Scalar("string"));

        Assert.NotEqual(
            Dictionaries(new DictionaryFile("a.csv", "name", names)).ValueOf(name)!.Value,
            Dictionaries(new DictionaryFile("b.csv", "name", names)).ValueOf(name)!.Value);
    }

    [Fact]
    public void TheDictionariesWhoseFieldNoParameterOrPropertyHasAreUnused()
    {
        var dictionaries = Dictionaries(new DictionaryFile("names.csv", "pastry_name", ["Eclair"]),
            new DictionaryFile("codes.csv", "code", ["C1"]),
            new DictionaryFile("cities.yaml", "city", ["Lille"]),
            new DictionaryFile("tags.csv", "tag", ["vegan"]),
            new DictionaryFile("errors.csv", "detail", ["none"]),
            new DictionaryFile("vat-numbers.yaml", "vatNumber", ["FR01404833048"]));

        Assert.Equal([new UnusedDictionaryTarget("vat-numbers.yaml", "vatNumber")], dictionaries.UnusedIn(Contract()));
    }

    [Fact]
    public void ADictionaryOfAPropertyOfAnObjectParameterOrOfTheRequestBodyIsUsed()
    {
        var filter = new OrderedDictionary<string, SchemaSpecification> { ["region"] = Scalar("string") };
        var body = new OrderedDictionary<string, SchemaSpecification> { ["quantity"] = Scalar("integer") };
        var contract = new RestContract(
            ApiIdentity.Of("API Pastry", "2.0"),
            new ContractPaths(
                new ContractOperations(
                [
                    new ContractOperation(
                        new OperationKey("POST /pastry"),
                        new OperationSpecification(
                            new RequestSpecification(
                                new ParameterSpecifications(new OrderedDictionary<string, SchemaSpecification> { ["filter"] = Object(filter) }),
                                Object(body)),
                            new ResponseSpecifications([]))),
                ]),
                new UnresolvedReferences([])));
        var dictionaries = Dictionaries(
            new DictionaryFile("regions.csv", "region", ["Nord"]),
            new DictionaryFile("quantities.csv", "quantity", ["3"]),
            new DictionaryFile("cities.csv", "city", ["Lille"]));

        Assert.Equal([new UnusedDictionaryTarget("cities.csv", "city")], dictionaries.UnusedIn(contract));
    }

    /// <summary>
    /// GET /pastry/{pastryName}?code: a 200 of pastries whose address has a city and whose tags are objects with a tag; a
    /// 404 whose body has a detail.
    /// </summary>
    private static RestContract Contract()
    {
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["pastryName"] = Scalar("string"),
            ["code"] = Scalar("string"),
        };
        var address = new OrderedDictionary<string, SchemaSpecification> { ["city"] = Scalar("string") };
        var tag = new OrderedDictionary<string, SchemaSpecification> { ["tag"] = Scalar("string") };
        var pastry = new OrderedDictionary<string, SchemaSpecification>
        {
            ["address"] = Object(address),
            ["tags"] = new SchemaSpecification(DeclaredValues.None(),
                new SchemaStructure(SchemaType.Of("array"), new SchemaMembers(Properties.None(), Object(tag)))),
        };
        var error = new OrderedDictionary<string, SchemaSpecification> { ["detail"] = Scalar("string") };
        var json = new MediaType("application/json");
        return new RestContract(ApiIdentity.Of("API Pastry", "2.0"),
            new ContractPaths(
                new ContractOperations(
                [
                    new ContractOperation(Read,
                        new OperationSpecification(new RequestSpecification(new ParameterSpecifications(parameters), null),
                            new ResponseSpecifications(
                            [
                                new ResponseSpecification("200",
                                    new DeclaredContent(json, new BodySpecification(Object(pastry), DeclaredExamples.None()))),
                                new ResponseSpecification("204", (DeclaredContent?)null),
                                new ResponseSpecification("404",
                                    new DeclaredContent(json, new BodySpecification(Object(error), DeclaredExamples.None()))),
                            ]))),
                ]),
                new UnresolvedReferences([])));
    }

    private static TeamDictionaries Dictionaries(params DictionaryFile[] dictionaries) =>
        new(Seed, dictionaries, new SeededDrawSource());

    private static ValueField Field(string name, SchemaSpecification schema) =>
        new(Read, ValuePath.ResponseBody().Property(name), name, schema, null);

    private static SchemaSpecification Scalar(string? type) =>
        new(DeclaredValues.None(), new SchemaStructure(SchemaType.Of(type), SchemaMembers.None()));

    private static SchemaSpecification Object(OrderedDictionary<string, SchemaSpecification> properties) =>
        new(DeclaredValues.None(),
            new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(properties), null)));
}
