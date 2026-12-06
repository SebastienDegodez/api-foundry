using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Which observed calls <c>traffic.dedup v1</c> puts in one class (E2.16): the partitions of each kind of field, swept two
/// calls at a time, and the bounds that keep untrusted traffic cheap. The acceptance scenarios decide the rule on pastry
/// sizes, statuses and one value outside the contract; this sweep covers the combinations they do not name one by one.
/// Port of TrafficDeduplicationTest.java.
/// </summary>
public sealed class TrafficDeduplicationTests
{
    private static readonly MediaType Json = new("application/json");
    private static readonly MediaType Text = new("text/plain");
    private static readonly string LongNumber = "1" + new string('0', 70);
    private static readonly RestContract Pastry = PastryContract();

    public static TheoryData<string, ObservedCall, ObservedCall, int, string> Pairs() => new()
    {
        { "a free name: one class", Read("/pastry/Millefeuille", "", "200", Body("L", "4.5")), Read("/pastry/Eclair", "", "200", Body("L", "3.2")), 1, "" },
        { "two enumerated sizes: two classes", Read("/pastry/Chou", "", "200", Body("S", "2.1")), Read("/pastry/Chou", "", "200", Body("M", "2.1")), 2, "" },
        {
            "two sizes outside the enumeration: one class, noted", Read("/pastry/Chou", "", "200", Body("XL", "2.1")),
            Read("/pastry/Chou", "", "200", Body("XXL", "2.1")), 1, "response.body.size"
        },
        {
            "a boolean's two values: two classes", Read("/pastry/Chou", "", "200", JsonBody("{\"available\":true}")),
            Read("/pastry/Chou", "", "200", JsonBody("{\"available\":false}")), 2, ""
        },
        {
            "a boolean written as text: outside", Read("/pastry/Chou", "", "200", JsonBody("{\"available\":\"yes\"}")),
            Read("/pastry/Chou", "", "200", JsonBody("{\"available\":\"no\"}")), 1, "response.body.available"
        },
        {
            "a field present, then absent: two classes", Read("/pastry/Chou", "", "200", JsonBody("{\"name\":\"Chou\"}")),
            Read("/pastry/Chou", "", "200", JsonBody("{}")), 2, ""
        },
        {
            "prices within the bounds: one class", Read("/pastry/Chou", "", "200", Body("S", "0.01")),
            Read("/pastry/Chou", "", "200", Body("S", "999.99")), 1, ""
        },
        {
            "prices over the bound, one too long to parse: one class, noted", Read("/pastry/Chou", "", "200", Body("S", "1000")),
            Read("/pastry/Chou", "", "200", Body("S", LongNumber)), 1, "response.body.price"
        },
        {
            "prices whose exponent no decimal holds: one class, noted", Read("/pastry/Chou", "", "200", Body("S", "1e9999999999")),
            Read("/pastry/Chou", "", "200", Body("S", "1e-9999999999")), 1, "response.body.price"
        },
        {
            "a price of a scale past the safe range: outside, noted", Read("/pastry/Chou", "", "200", Body("S", "1e-2000")),
            Read("/pastry/Chou", "", "200", Body("S", "1000")), 1, "response.body.price"
        },
        {
            "an enumerated number written 1, then 1.0: one class", Read("/pastry/Chou", "", "200", JsonBody("{\"portions\":1}")),
            Read("/pastry/Chou", "", "200", JsonBody("{\"portions\":1.0}")), 1, ""
        },
        {
            "two enumerated numbers: two classes", Read("/pastry/Chou", "", "200", JsonBody("{\"portions\":1}")),
            Read("/pastry/Chou", "", "200", JsonBody("{\"portions\":2}")), 2, ""
        },
        {
            "an enumerated number no decimal holds, then one not enumerated: one class, noted",
            Read("/pastry/Chou", "", "200", JsonBody("{\"portions\":1e9999999999}")),
            Read("/pastry/Chou", "", "200", JsonBody("{\"portions\":3}")), 1, "response.body.portions"
        },
        {
            "an unbounded weight, however large: one class, allowed", Read("/pastry/Chou", "", "200", JsonBody("{\"weight\":1e9999999999}")),
            Read("/pastry/Chou", "", "200", JsonBody("{\"weight\":2.5}")), 1, ""
        },
        {
            "a price written as text: outside", Read("/pastry/Chou", "", "200", Body("S", "\"cheap\"")),
            Read("/pastry/Chou", "", "200", Body("S", "1000")), 1, "response.body.price"
        },
        {
            "a nested field present, then absent: two classes",
            Read("/pastry/Chou", "", "200", JsonBody("{\"baker\":{\"email\":\"karim@example.com\"}}")),
            Read("/pastry/Chou", "", "200", JsonBody("{\"baker\":{}}")), 2, ""
        },
        {
            "query counts within the bounds: one class", Read("/pastry/Chou", "count=3", "200", JsonBody("{}")),
            Read("/pastry/Chou", "count=7", "200", JsonBody("{}")), 1, ""
        },
        {
            "a query count of another type and one over the bound: one class, noted", Read("/pastry/Chou", "count=abc", "200", JsonBody("{}")),
            Read("/pastry/Chou", "count=42", "200", JsonBody("{}")), 1, "request.parameters.count"
        },
        {
            "two query sizes of the enumeration: two classes", Read("/pastry/Chou", "size=S", "200", JsonBody("{}")),
            Read("/pastry/Chou", "size=L", "200", JsonBody("{}")), 2, ""
        },
        {
            "a JSON body, then a text body: two classes", Read("/pastry/Chou", "", "200", JsonBody("{}")),
            Read("/pastry/Chou", "", "200", new ObservedBody("{}", Text)), 2, ""
        },
        {
            "an unreadable body carries no field: one class with an empty object", Read("/pastry/Chou", "", "200", JsonBody("{\"size")),
            Read("/pastry/Chou", "", "200", JsonBody("{}")), 1, ""
        },
        {
            "a status the contract does not declare reads no response field: one class", Read("/pastry/Chou", "", "500", Body("S", "1")),
            Read("/pastry/Chou", "", "500", Body("XL", "1")), 1, ""
        },
        {
            "an order quantity of another type: outside, noted", Create("{\"pastry\":\"Chou\",\"quantity\":\"two\"}"),
            Create("{\"pastry\":\"Chou\",\"quantity\":false}"), 1, "request.body.quantity"
        },
        {
            "an order quantity written as a JSON string of digits: outside, noted", Create("{\"pastry\":\"Chou\",\"quantity\":\"42\"}"),
            Create("{\"pastry\":\"Chou\",\"quantity\":\"7\"}"), 1, "request.body.quantity"
        },
        { "two whole quantities: one class", Create("{\"pastry\":\"Chou\",\"quantity\":2}"), Create("{\"pastry\":\"Eclair\",\"quantity\":12}"), 1, "" },
    };

    [Theory]
    [MemberData(nameof(Pairs))]
    public void TwoCallsFallInOneClassWhenEveryDeclaredFieldHasTheSamePartition(
        string rule, ObservedCall first, ObservedCall second, int classes, string outside)
    {
        var cases = new ObservedCalls([first, second]).CasesFor(Pastry).Stream().ToList();

        Assert.True(cases.Count == classes, rule);
        Assert.Equal(classes == 1 ? [2] : [1, 1], cases.Select(found => found.Calls().Value));
        Assert.Equal(outside, OutsideContract(cases[0].Candidate()));
    }

    [Fact]
    public void TheCandidateOfAClassIsItsFirstCallNamedAfterTheTechniqueAndCitingTrafficDedup()
    {
        var cases = new ObservedCalls(
        [
            Read("/pastry/Millefeuille", "", "200", Body("L", "4.5")),
            Read("/pastry/Eclair", "", "200", Body("L", "3.2")),
            Read("/pastry/Chou", "", "200", null),
        ]).CasesFor(Pastry);

        var first = cases.Candidates().Stream().First();
        Assert.Equal(["traffic-1", "traffic-2"], cases.Candidates().Stream().Select(example => example.Name()));
        var parameters = new Dictionary<string, ExampleValue>();
        first.Request().Parameters.ForEach((name, value) => parameters[name] = value);
        Assert.Equal(new Dictionary<string, ExampleValue> { ["name"] = new("\"Millefeuille\"") }, parameters);
        Assert.Equal(new AlgorithmReference("traffic.dedup", 1), first.Algorithm());
        Assert.Equal([2, 1], cases.Stream().Select(found => found.Calls().Value));
        Assert.Equal([new ValueNote(ValuePath.ResponseBody(), "IncompleteExchange")], cases.Candidates().Stream().ToList()[1].Values().Notes);
    }

    [Fact]
    public void ACandidateOutsideTheContractCarriesItsNoteBeforeItsIncompleteness()
    {
        var candidate = new ObservedCalls([Read("/pastry/Chou", "count=abc", "200", null)]).CasesFor(Pastry).Candidates().Stream().First();

        Assert.Equal(
            [new ValueNote(new ValuePath("request.parameters.count"), "OutsideContract"), new ValueNote(ValuePath.ResponseBody(), "IncompleteExchange")],
            candidate.Values().Notes);
    }

    [Fact]
    public void ACallCountStartsAtOne()
    {
        Assert.Throws<ArgumentException>(() => new CallCount(0));
        Assert.Equal(new CallCount(2), CallCount.One().PlusOne());
    }

    private static string OutsideContract(Example candidate) =>
        string.Join(", ", candidate.Values().Notes.Where(note => note.Reason == ValueNote.OutsideContract).Select(note => note.Path.Text));

    private static ObservedBody Body(string size, string price) => JsonBody("{\"name\":\"Chou\",\"size\":\"" + size + "\",\"price\":" + price + "}");

    private static ObservedBody JsonBody(string content) => new(content, Json);

    private static ObservedCall Read(string path, string query, string status, ObservedBody? body) =>
        new(new ObservedRequest(new CallTarget("GET", path), new ObservedInput(query, null)), new ObservedResponse(status, body));

    private static ObservedCall Create(string body) =>
        new(new ObservedRequest(new CallTarget("POST", "/order"), new ObservedInput("", JsonBody(body))), new ObservedResponse("201", null));

    private static RestContract PastryContract()
    {
        var text = Scalar("string", EnumeratedValues.None(), NumericRange.None());
        var sizes = new EnumeratedValues([Quoted("S"), Quoted("M"), Quoted("L")]);
        var pastry = Object(new Dictionary<string, SchemaSpecification>
        {
            ["name"] = text,
            ["size"] = Scalar("string", sizes, NumericRange.None()),
            ["price"] = Scalar("number", EnumeratedValues.None(), new NumericRange(Bound("0.01"), Bound("999.99"))),
            ["available"] = Scalar("boolean", EnumeratedValues.None(), NumericRange.None()),
            ["portions"] = Scalar("number", new EnumeratedValues([new ExampleValue("1"), new ExampleValue("2")]), NumericRange.None()),
            ["weight"] = Scalar("number", EnumeratedValues.None(), NumericRange.None()),
            ["baker"] = Object(new Dictionary<string, SchemaSpecification> { ["email"] = text }),
        });
        var parameters = new OrderedDictionary<string, SchemaSpecification>
        {
            ["name"] = text,
            ["size"] = Scalar("string", sizes, NumericRange.None()),
            ["count"] = Scalar("integer", EnumeratedValues.None(), new NumericRange(Bound("1"), Bound("10"))),
        };
        var read = new ContractOperation(
            new OperationKey("GET /pastry/{name}"),
            new OperationSpecification(
                new RequestSpecification(new ParameterSpecifications(parameters), null),
                new ResponseSpecifications([new ResponseSpecification("200", new DeclaredContent(Json, new BodySpecification(pastry, DeclaredExamples.None())))])));
        var create = new ContractOperation(
            new OperationKey("POST /order"),
            new OperationSpecification(
                new RequestSpecification(
                    ParameterSpecifications.None(),
                    Object(new Dictionary<string, SchemaSpecification>
                    {
                        ["pastry"] = text,
                        ["quantity"] = Scalar("integer", EnumeratedValues.None(), NumericRange.None()),
                    })),
                new ResponseSpecifications([new ResponseSpecification("201", (DeclaredContent?)null)])));
        return new RestContract(ApiIdentity.Of("API Pastry", "2.0"), new ContractPaths(new ContractOperations([read, create]), new UnresolvedReferences([])));
    }

    private static NumericBound Bound(string value) => new(decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture), false);

    private static SchemaSpecification Scalar(string type, EnumeratedValues values, NumericRange range) =>
        new(new DeclaredValues(null, values), new SchemaStructure(SchemaType.Of(type), SchemaMembers.None()), new SchemaConstraints(range, (string?)null));

    /// <summary>Java's Map.of, its names sorted, as the Java test sorts them.</summary>
    private static SchemaSpecification Object(Dictionary<string, SchemaSpecification> properties)
    {
        var byName = new OrderedDictionary<string, SchemaSpecification>();
        foreach (var name in properties.Keys.Order(StringComparer.Ordinal))
        {
            byName[name] = properties[name];
        }
        return new SchemaSpecification(
            DeclaredValues.None(), new SchemaStructure(SchemaType.Of("object"), new SchemaMembers(new Properties(byName), null)));
    }

    private static ExampleValue Quoted(string text) => new("\"" + text + "\"");
}
