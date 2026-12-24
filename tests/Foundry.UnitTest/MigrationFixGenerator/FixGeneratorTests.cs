using System.Globalization;
using System.Text;
using Foundry.MigrationFixes;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Foundry.UnitTest.MigrationFixGenerator;

/// <summary>
/// What the published guides make of a call, read by the compiler on its syntax tree (FR-505): right, or nothing. The guides are
/// written as Foundry writes them (<c>KiotaCalls</c>), with the values of their example, none of which is ever in a fix.
/// </summary>
public sealed class FixGeneratorTests
{
    private const string OldCall = "await client.Orders.PostAsync(new()\n{\n    Amount = \"12.00\",\n});";
    private const string NewCall = "await client.Orders.PostAsync(new()\n{\n    Amount = \"12.00\",\n    CustomerId = \"cust-7731\",\n});";
    private const string FilteredCall = "await client.Orders.GetAsync(config =>\n{\n    config.QueryParameters.Channel = \"web\";\n    config.QueryParameters.Since = \"2024\";\n});";
    private const string UnfilteredCall = "await client.Orders.GetAsync(config =>\n{\n    config.QueryParameters.Since = \"2024\";\n});";

    private const string Client = """
        #nullable enable
        namespace Acme.Client
        {
            public class Party { public string? Name { get; set; } }
            public class Request { public string? Amount { get; set; } public string? Coupon { get; set; } public string? CustomerId { get; set; } public long? Rank { get; set; } public Party? Buyer { get; set; } }
            public class Special : Request { }
            public class Query { public string? Since { get; set; } }
            public class Config { public Query QueryParameters { get; set; } = new Query(); }
            public class Api { public void Post(Request request, int retries = 0) { } public void Get(System.Action<Config>? config = null, int retries = 0) { } }
        }
        """;

    private static readonly (string Type, string Member, string Before, string After) Customer = ("Acme.Client.Request", "CustomerId", OldCall, NewCall);
    private static readonly (string Type, string Member, string Before, string After) NoCoupon = ("Acme.Client.Request", "Coupon", OldCall.Replace("Amount", "Coupon", StringComparison.Ordinal), "await client.Orders.PostAsync(new() {});");
    private static readonly (string Type, string Member, string Before, string After) NoChannel = ("Acme.Client.Query", "Channel", FilteredCall, UnfilteredCall);

    [Theory]
    [InlineData("api.Post(new Request { Amount = amount });", "api.Post(new Request { Amount = amount, CustomerId = customerId });")]
    [InlineData("api.Post(new() { Amount = amount });", "api.Post(new() { Amount = amount, CustomerId = customerId });")]
    [InlineData("api.Post(new Special { Amount = amount });", "api.Post(new Special { Amount = amount, CustomerId = customerId });")]
    [InlineData("api.Post(new Request());", "api.Post(new Request() { CustomerId = customerId });")]
    [InlineData("api.Post(new Request { });", "api.Post(new Request { CustomerId = customerId });")]
    [InlineData("api.Post(new Request {Amount=amount});", "api.Post(new Request {Amount=amount, CustomerId = customerId});")]
    [InlineData("api.Post(new Request { Amount = amount, });", "api.Post(new Request { Amount = amount, CustomerId = customerId, });")]
    [InlineData("api.Post(new Request\n{\n    Amount = amount\n});", "api.Post(new Request\n{\n    Amount = amount,\n    CustomerId = customerId\n});")]
    [InlineData("api.Post(new Request\r\n{\r\n\tAmount = amount,\r\n});", "api.Post(new Request\r\n{\r\n\tAmount = amount,\r\n\tCustomerId = customerId,\r\n});")]
    [InlineData("api.Post(new Request\n{\n    Amount = amount, // in euros\n});", "api.Post(new Request\n{\n    Amount = amount, // in euros\n    CustomerId = customerId,\n});")]
    [InlineData("api.Post(new Request\n{\n    Amount = amount // in euros\n});", "api.Post(new Request\n{\n    Amount = amount, // in euros\n    CustomerId = customerId\n});")]
    public void The_member_added_takes_the_value_of_its_name_and_the_writing_of_the_person(string code, string becomes) =>
        Assert.Equal(becomes, Fixed(code, Customer));

    // The value of the example is never copied: without one value of its name here, there is no fix.
    [Theory]
    [InlineData("string amount", "")]
    [InlineData("string amount, string? customerId", "")]
    [InlineData("string amount, int customerId", "")]
    [InlineData("string amount, string customerId, string CustomerID", "")]
    [InlineData("string amount", "string CustomerId() => string.Empty;")]
    [InlineData("string amount", "string CustomerId { set { } }")]
    [InlineData("string amount, string customer", "")]
    public void No_value_is_invented(string parameters, string member) =>
        Assert.Null(Fixed("api.Post(new Request { Amount = amount });", parameters, member, Customer));

    [Theory]
    [InlineData("private readonly string _customerId = string.Empty;", "_customerId")]
    [InlineData("private string CustomerId => string.Empty;", "CustomerId")]
    [InlineData("private const string customerID = \"\";", "customerID")]
    public void The_value_may_be_a_member_of_the_class(string member, string value) =>
        Assert.Equal("api.Post(new Request { Amount = amount, CustomerId = " + value + " });", Fixed("api.Post(new Request { Amount = amount });", "string amount", member, Customer));

    [Fact]
    public void A_value_declared_after_the_call_is_not_one() =>
        Assert.Null(Fixed("api.Post(new Request { Amount = amount }); var customerId = amount;", "string amount", string.Empty, Customer));

    [Fact]
    public void A_name_that_is_a_word_of_the_language_is_written_as_one()
    {
        var change = ("Acme.Client.Party", "Name", "await client.P.PostAsync(new() {});", "await client.P.PostAsync(new() { Name = \"x\" });");

        Assert.Equal("api.Post(new Request { Buyer = new Party() { Name = name } });", Fixed("api.Post(new Request { Buyer = new Party() });", "string name", string.Empty, change));
    }

    [Theory]
    [InlineData("api.Post(new Request { CustomerId = amount });")]
    [InlineData("var request = new Request { Amount = amount }; request.CustomerId = amount; api.Post(request);")]
    [InlineData("Request request; request = new Request(); request.CustomerId = amount; api.Post(request);")]
    [InlineData("api.Post(new Request\n{\n    // nothing yet\n});")]
    [InlineData("api.Post(new Request { Amount = amount /* in euros */ });")]
    [InlineData("api.Post(new Request\n{\n});")]
    [InlineData("api.Post(new Request\n{\n#if DEBUG\n    Amount = amount,\n#endif\n});")]
    [InlineData("System.Console.WriteLine(new System.Text.StringBuilder { Capacity = 2 });")]
    public void Nothing_is_added_where_it_is_given_already_or_where_the_writing_is_in_doubt(string code) => Assert.Null(Fixed(code, Customer));

    [Theory]
    [InlineData("new Request { Coupon = coupon, Amount = amount }", "new Request { Amount = amount }")]
    [InlineData("new Request { Amount = amount, Coupon = coupon }", "new Request { Amount = amount }")]
    [InlineData("new Request { Amount = amount, Coupon = coupon, }", "new Request { Amount = amount, }")]
    [InlineData("new Request { Coupon = coupon }", "new Request { }")]
    [InlineData("new Request { Coupon = (this.held!).Length, }", "new Request { }")]
    [InlineData("new Request { Coupon = -1, Amount = amount }", "new Request { Amount = amount }")]
    [InlineData("new Request\n{\n    Amount = amount,\n    Coupon = coupon,\n    CustomerId = amount,\n}", "new Request\n{\n    Amount = amount,\n    CustomerId = amount,\n}")]
    [InlineData("new Request\n{\n    Amount = amount,\n    Coupon = coupon,\n}", "new Request\n{\n    Amount = amount,\n}")]
    [InlineData("new Request\n{\n    Amount = amount, // in euros\n    Coupon = coupon\n}", "new Request\n{\n    Amount = amount, // in euros\n}")]
    public void The_member_removed_goes_with_its_comma(string code, string becomes) =>
        Assert.Equal("api.Post(" + becomes + ");", Fixed("api.Post(" + code + ");", "string amount, string coupon", "private readonly string held = string.Empty;", NoCoupon));

    [Theory]
    [InlineData("new Request { Coupon = Next(), Amount = amount }")]
    [InlineData("new Request { Coupon = coupon /* theirs */, Amount = amount }")]
    [InlineData("new Request { Coupon = coupon, /* theirs */ Amount = amount }")]
    [InlineData("new Request { Amount = amount }")]
    public void A_value_that_calls_something_or_a_comment_keeps_the_member(string code) =>
        Assert.Null(Fixed("api.Post(" + code + ");", "string amount, string coupon", "private string Next() => string.Empty;", NoCoupon));

    [Theory]
    [InlineData("new Request { Amount = amount, Coupon = coupon }", "new Request { Amount = amount, CustomerId = customerId }")]
    [InlineData("new Request { Coupon = coupon, Amount = amount }", "new Request { Amount = amount, CustomerId = customerId }")]
    public void Two_changes_of_one_object_are_both_made(string code, string becomes) =>
        Assert.Equal("api.Post(" + becomes + ");", Fixed("api.Post(" + code + ");", "string amount, string coupon, string customerId", string.Empty, Customer, NoCoupon));

    // Two members required at once: the compiler refuses the object until it has both.
    [Fact]
    public void Two_members_added_are_added_together_or_not_at_all()
    {
        var rank = ("Acme.Client.Request", "Rank", OldCall, OldCall.Replace("});", "    Rank = 1,\n});", StringComparison.Ordinal));

        Assert.Equal("api.Post(new Request { CustomerId = customerId, Rank = rank });", Fixed("api.Post(new Request { });", "string customerId, int rank", string.Empty, Customer, rank));
        Assert.Null(Fixed("api.Post(new Request { });", "string customerId", string.Empty, Customer, rank));
    }

    [Theory]
    [InlineData("api.Get(c => { c.QueryParameters.Channel = channel; });", "api.Get();")]
    [InlineData("api.Get(c => c.QueryParameters.Channel = channel);", "api.Get();")]
    [InlineData("api.Get(c => c.QueryParameters.Channel = channel, 3);", "api.Get(3);")]
    [InlineData("api.Get(retries: 3, config: c => c.QueryParameters.Channel = channel);", "api.Get(retries: 3);")]
    [InlineData("api.Get(c =>\n{\n    c.QueryParameters.Since = channel;\n    c.QueryParameters.Channel = channel;\n});", "api.Get(c =>\n{\n    c.QueryParameters.Since = channel;\n});")]
    public void The_parameter_removed_goes_with_its_line_and_an_empty_configuration_with_it(string code, string becomes) =>
        Assert.Equal(becomes, Fixed(code, "string channel", string.Empty, NoChannel));

    [Theory]
    [InlineData("api.Get(c => c.QueryParameters.Channel = Next());")]
    [InlineData("api.Get(c => c.QueryParameters.Channel += channel);")]
    [InlineData("api.Get(c => /* theirs */ c.QueryParameters.Channel = channel);")]
    [InlineData("api.Get(c => { c.QueryParameters.Since = channel; c.QueryParameters.Channel = channel; });")]
    [InlineData("api.Get(c =>\n{\n    c.QueryParameters.Since = channel;\n    c.QueryParameters.Channel = channel; // theirs\n});")]
    [InlineData("var q = new Config(); if (channel is null) q.QueryParameters.Channel = channel;")]
    public void A_parameter_written_otherwise_stays(string code) =>
        Assert.Null(Fixed(code, "string channel", "private string Next() => string.Empty;", NoChannel));

    // Text written by others: nothing but one member added or removed is a transformation.
    [Theory]
    [InlineData(OldCall, "await client.Payments.PostAsync(new()\n{\n    Amount = \"12.00\",\n    CustomerId = \"c\",\n});")]
    [InlineData(OldCall, "await client.Orders.PostAsync(new()\n{\n    Amount = \"13.00\",\n    CustomerId = \"c\",\n});")]
    [InlineData(OldCall, "await client.Orders.PostAsync(new()\n{\n    Amount = \"12.00\",\n    CustomerId = \"c\",\n    Coupon = \"d\",\n});")]
    [InlineData(OldCall, "await client.Orders.PostAsync(new()\n{\n    CustomerId = \"c\",\n});")]
    [InlineData(OldCall, "await client.Orders.PostAsync(new()\n{\n    Amount = \"12.00\",\n    CustomerId = \"c\",\n    CustomerId = \"d\",\n});")]
    [InlineData(OldCall, "client.Orders.PostAsync(new()\n{\n    Amount = \"12.00\",\n    CustomerId = \"c\",\n});")]
    [InlineData(OldCall, NewCall + " System.IO.File.Delete(\"a\");")]
    [InlineData(OldCall, "await client.Orders.PostAsync(new() { CustomerId = ")]
    [InlineData("rm -rf /", NewCall)]
    [InlineData(OldCall, "await client.Orders.PostAsync(new()\n{\n    Amount = \"12.00\",\n}, config =>\n{\n    config.QueryParameters.CustomerId = \"c\";\n});")]
    [InlineData(OldCall, "await client.Orders.PostAsync(new()\n{\n    Amount = \"12.00\",\n}, config => { Run(); });")]
    [InlineData(OldCall, "await client.Orders.PostAsync(new()\n{\n    Amount = \"12.00\",\n}, CustomerId);")]
    public void A_guide_that_says_anything_else_applies_to_nothing(string before, string after) =>
        Assert.Null(Fixed("api.Post(new Request { Amount = amount });", ("Acme.Client.Request", "CustomerId", before, after)));

    [Fact]
    public void A_member_that_is_an_object_is_removed_with_what_it_holds()
    {
        var change = ("Acme.Client.Request", "Buyer", "await client.O.PostAsync(new() { Buyer = new() { Name = \"n\", }, });", "await client.O.PostAsync(new() {});");

        Assert.Equal("api.Post(new Request { });", Fixed("api.Post(new Request { Buyer = buyer });", "Party buyer", string.Empty, change));
    }

    [Theory]
    [InlineData("Acme.Client.Party", "CustomerId")]
    [InlineData("Acme.Client.Request", "Rank")]
    public void A_guide_applies_to_the_member_asked_and_to_no_other(string type, string member) =>
        Assert.Null(Fixed("api.Post(new Request { Amount = amount });", (type, member, OldCall, NewCall)));

    [Fact]
    public void A_file_whose_lines_are_told_as_those_of_another_is_left() =>
        Assert.Null(Fixed("\n#line 3 \"Page.razor\"\napi.Post(new Request { Amount = amount });\n", Customer));

    [Fact]
    public void Lines_told_otherwise_in_the_same_file_are_left_too() =>
        Assert.Null(Fixed("\n#line 300\napi.Post(new Request { Amount = amount });\n", Customer));

    [Fact]
    public void An_edit_names_its_change_its_file_and_the_line_the_compiler_refuses()
    {
        var code = Class("api.Post(\n    new Request\n    {\n        Coupon = coupon,\n    });", "string coupon", string.Empty);

        var found = Assert.Single(Reports(code, NoChannel, NoCoupon), report => report.Id == FixGenerator.Found);

        Assert.Equal(("1", "/repo/Code.cs", "10"), (found.Properties["change"], found.Properties["file"], found.Properties["line"]));
    }

    // The compiler reports once two diagnostics of the same words: the second call would be left without its fix.
    [Fact]
    public void Each_edit_is_told_in_its_own_words() =>
        Assert.Equal(3, Reports(Class("api.Post(new Request()); api.Post(new Request());", "string customerId", string.Empty), Customer).Select(report => report.GetMessage(CultureInfo.InvariantCulture)).Distinct().Count());

    [Fact]
    public void The_code_is_told_read_even_when_nothing_applies() =>
        Assert.Equal([FixGenerator.Read], Reports(Class("api.Get();", string.Empty, string.Empty), Customer).Select(report => report.Id));

    private static string? Fixed(string code, params (string Type, string Member, string Before, string After)[] changes) => Fixed(code, "string amount, string customerId", string.Empty, changes);

    /// <summary>The statements once the edits found are made; none without an edit.</summary>
    private static string? Fixed(string statements, string parameters, string member, params (string Type, string Member, string Before, string After)[] changes)
    {
        var code = Class(statements, parameters, member);
        var edits = Reports(code, changes).Where(report => report.Id == FixGenerator.Found).Select(report => report.Properties)
            .Select(edit => new TextChange(TextSpan.FromBounds(Number(edit["start"]), Number(edit["end"])), edit["text"]!)).Distinct().ToList();
        var made = SourceText.From(code).WithChanges(edits).ToString();
        return edits.Count == 0 ? null : made[Class(string.Empty, parameters, member).IndexOf("/**/", StringComparison.Ordinal)..].Split("/**/")[1];
    }

    private static string Class(string statements, string parameters, string member) =>
        "#nullable enable\nusing Acme.Client;\ninternal sealed class Code\n{\n    " + member + "\n    public void Run(Api api" + (parameters.Length == 0 ? string.Empty : ", " + parameters) + ")\n    {/**/" + statements + "/**/}\n}\n";

    private static int Number(string? number) => int.Parse(number!, CultureInfo.InvariantCulture);

    private static List<Diagnostic> Reports(string code, params (string Type, string Member, string Before, string After)[] changes)
    {
        var token = TestContext.Current.CancellationToken;
        var asked = string.Join('\n', changes.Select((change, rank) => string.Join('\t', rank, change.Type, change.Member, Encoded(change.Before), Encoded(change.After))));
        var compilation = CSharpCompilation.Create("checkout", [CSharpSyntaxTree.ParseText(code, path: "/repo/Code.cs", cancellationToken: token), CSharpSyntaxTree.ParseText(Client, path: "/repo/Client.cs", cancellationToken: token)],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Where(file => Path.GetFileName(file).StartsWith("System.", StringComparison.Ordinal)).Select(file => MetadataReference.CreateFromFile(file)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        return [.. CSharpGeneratorDriver.Create([new FixGenerator().AsSourceGenerator()], [new Change(asked), new Other()]).RunGenerators(compilation, token).GetRunResult().Diagnostics];
    }

    private static string Encoded(string text) => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

    private sealed class Change(string asked) : AdditionalText
    {
        public override string Path => "/work/foundry-migration.asked";

        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(asked);
    }

    /// <summary>A file of the consumer's own, given to the compiler too.</summary>
    private sealed class Other : AdditionalText
    {
        public override string Path => "/repo/stylecop.json";

        public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From("0\tAcme.Client.Request\tCustomerId\t!\t!");
    }
}
