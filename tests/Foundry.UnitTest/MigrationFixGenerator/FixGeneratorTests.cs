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
            public class Request { public string? Amount { get; set; } public string? Coupon { get; set; } public string? CustomerId { get; set; } public long? Rank { get; set; } public Party? Buyer { get; set; } public string? Voucher { get; set; } public string? NewLine { get; set; } }
            public class Special : Request { }
            public class Config { public Api.Query QueryParameters { get; set; } = new Api.Query(); }
            public class Api { public class Query { public string? Since { get; set; } public string? SalesChannel { get; set; } } public void Post(Request request, int retries = 0) { } public void Get(System.Action<Config>? config = null, int retries = 0) { } }
        }
        """;

    /// <summary>Read once for the whole class: they are held out of the memory the garbage collector counts, and stay there for as long as it does not run.</summary>
    private static readonly IReadOnlyList<MetadataReference> Framework = [.. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
        .Where(file => Path.GetFileName(file).StartsWith("System.", StringComparison.Ordinal)).Select(file => MetadataReference.CreateFromFile(file))];

    private static readonly (string Type, string Member, string Before, string After) Customer = ("Acme.Client.Request", "CustomerId", OldCall, NewCall);
    private static readonly (string Type, string Member, string Before, string After) NoCoupon = ("Acme.Client.Request", "Coupon", OldCall.Replace("Amount", "Coupon", StringComparison.Ordinal), "await client.Orders.PostAsync(new() {});");
    private static readonly (string Type, string Member, string Before, string After) Voucher = ("Acme.Client.Request", "Voucher", OldCall, NewCall.Replace("CustomerId", "Voucher", StringComparison.Ordinal));
    private static readonly (string Type, string Member) NewVoucher = ("Acme.Client.Request", "Voucher");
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
    [InlineData("private static string CustomerId => System.Environment.MachineName;", "CustomerId")]
    [InlineData("private static string CustomerId { get { return System.Environment.MachineName; } }", "CustomerId")]
    [InlineData("private string CustomerId { get; set; } = \"none\";", "CustomerId")]
    [InlineData("private string _customerId = \"none\";", "_customerId")]
    [InlineData("private string CustomerId { get; } = string.Empty; private const string customerID = \"\";", "CustomerId")]
    public void The_value_may_be_a_member_of_the_class(string member, string value) =>
        Assert.Equal("api.Post(new Request { Amount = amount, CustomerId = " + value + " });", Fixed("api.Post(new Request { Amount = amount });", "string amount", member, Customer));

    // A constant is the name of a header, of a claim, of a form key: it compiles, and says "customer_id" for the customer.
    [Theory]
    [InlineData("", "private const string CustomerId = \"customer_id\";")]
    [InlineData("", "private static readonly string CustomerId = \"customer_id\";")]
    [InlineData("const string customerId = \"customer_id\"; ", "")]
    [InlineData("", "private static string CustomerId => \"customer_id\";")]
    [InlineData("", "private static string CustomerId { get; } = \"customer_id\";")]
    [InlineData("", "private static string CustomerId { get; } = 7.ToString();")]
    [InlineData("", "private static string CustomerId { get => \"customer_id\"; }")]
    [InlineData("", "private static string CustomerId { get { return \"customer_id\"; } }")]
    [InlineData("", "private string CustomerId => \"customer_\" + \"id\";")]
    [InlineData("", "private string CustomerId { get; } = \"customer_id\";")]
    [InlineData("", "private readonly string _customerId = \"customer_id\";")]
    public void A_constant_is_not_the_value(string before, string member) =>
        Assert.Null(Fixed(before + "api.Post(new Request { Amount = amount });", "string amount", member, Customer));

    [Fact]
    public void A_static_property_whose_code_is_not_there_to_read_is_not_either()
    {
        var member = ("Acme.Client.Request", "NewLine", OldCall, NewCall.Replace("CustomerId", "NewLine", StringComparison.Ordinal));

        Assert.DoesNotContain(Reports("using static System.Environment;\n" + Class("api.Post(new Request());", string.Empty, string.Empty), member), report => report.Id == FixGenerator.Found);
    }

    [Fact]
    public void A_constant_of_a_class_imported_is_not_either() =>
        Assert.DoesNotContain(Reports("using static Names;\n" + Class("api.Post(new Request());", string.Empty, string.Empty) + "internal static class Names { public const string CustomerId = \"customer_id\"; }", Customer), report => report.Id == FixGenerator.Found);

    // The compiler knows what a local holds where it is read, whatever its type says: « var » is string? for it.
    [Theory]
    [InlineData("var customerId = amount.Trim(); ", "string amount")]
    [InlineData("if (customerId is null) { return; } ", "string amount, string? customerId")]
    [InlineData("string? customerId = null; customerId = amount; ", "string amount")]
    public void A_value_that_is_not_null_here_is_given(string before, string parameters) =>
        Assert.Equal(before + "api.Post(new Request { Amount = amount, CustomerId = customerId });", Fixed(before + "api.Post(new Request { Amount = amount });", parameters, string.Empty, Customer));

    [Theory]
    [InlineData("var customerId = Found(); ", "private string? Found() => null;")]
    [InlineData("string? customerId = amount; customerId = null; ", "")]
    [InlineData("", "[System.Diagnostics.CodeAnalysis.MaybeNull] private string CustomerId => null;")]
    [InlineData("\n#nullable disable\n string customerId = null; ", "")]
    public void A_value_that_may_be_null_here_is_not(string before, string member) =>
        Assert.Null(Fixed(before + "api.Post(new Request { Amount = amount });", "string amount", member, Customer));

    [Fact]
    public void A_number_is_never_null_whatever_the_code_says_of_nulls()
    {
        var rank = ("Acme.Client.Request", "Rank", OldCall, OldCall.Replace("});", "    Rank = 1,\n});", StringComparison.Ordinal));

        Assert.EndsWith("api.Post(new Request { Rank = rank });", Fixed("\n#nullable disable\n api.Post(new Request { });", "int rank", string.Empty, rank), StringComparison.Ordinal);
    }

    // The most useful thing to tell of a call without fix: nothing here has that name.
    [Fact]
    public void A_field_of_the_object_is_nothing_in_a_static_method()
    {
        const string held = "private readonly string _customerId = string.Empty; private static void Other(Api api, string amount) { ";

        Assert.Equal([FixGenerator.NoValue, FixGenerator.Read], Reports(Class("api.Get();", string.Empty, held + "api.Post(new Request { Amount = amount }); }"), Customer).Select(report => report.Id));
        Assert.Equal([FixGenerator.Found, FixGenerator.Read], Reports(Class("api.Get();", string.Empty, held + "var customerId = amount; api.Post(new Request { Amount = amount }); }"), Customer).Select(report => report.Id));
    }

    [Theory]
    [InlineData("string amount", "", true)]
    [InlineData("string amount", "string CustomerId() => string.Empty;", true)]
    [InlineData("string amount, string? customerId", "", false)]
    [InlineData("string amount", "private const string CustomerId = \"customer_id\";", false)]
    [InlineData("string amount, string customerId", "", false)]
    public void A_call_with_nothing_of_the_name_of_the_member_is_told_so(string parameters, string member, bool told)
    {
        var report = Reports(Class("api.Post(new Request { Amount = amount });", parameters, member), Customer).Where(report => report.Id == FixGenerator.NoValue).ToList();

        Assert.Equal(told ? [("0", "/repo/Code.cs", "7")] : [], report.Select(found => (found.Properties["change"], found.Properties["file"], found.Properties["line"])));
    }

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

    // Another method gives the member to a variable of the same name: it is not this object.
    [Theory]
    [InlineData("var request = new Request { Amount = amount };")]
    [InlineData("Request request; request = new Request { Amount = amount };")]
    public void A_member_given_to_another_variable_of_the_same_name_does_not_stop_the_fix(string code) =>
        Assert.Equal(code.Replace("amount }", "amount, CustomerId = customerId }", StringComparison.Ordinal),
            Fixed(code, "string amount, string customerId", "private static void Other(Request request, string amount) { request.CustomerId = amount; }", Customer));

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

    // coupon becomes voucher: the value of the one is not lost because the other has no fix.
    [Theory]
    [InlineData("new Request { Amount = amount, Coupon = coupon }")]
    [InlineData("new Request\n{\n    Amount = amount,\n    Coupon = coupon,\n}")]
    [InlineData("new Special { Coupon = coupon }")]
    public void A_member_whose_new_name_may_be_one_the_version_adds_stays(string code)
    {
        Assert.Null(Fixed("api.Post(" + code + ");", "string amount, string coupon", string.Empty, [NewVoucher], NoCoupon, Voucher));
        Assert.Null(Fixed("api.Post(" + code + ");", "string amount, string coupon", string.Empty, [NewVoucher], NoCoupon));
        Assert.Null(Fixed("api.Post(" + code + ");", "string amount, string coupon, string customerId", string.Empty, [NewVoucher], NoCoupon, Customer));
    }

    [Theory]
    [InlineData("new Request { Coupon = coupon, Voucher = amount }", "new Request { Voucher = amount }", "Acme.Client.Request")]
    [InlineData("new Request { Coupon = coupon }", "new Request { }", "Acme.Client.Party")]
    [InlineData("new Request { Coupon = coupon }", "new Request { }", "Acme.Client.Special")]
    public void A_member_goes_when_the_object_has_the_new_one_or_when_another_type_gets_it(string code, string becomes, string holder) =>
        Assert.Equal("api.Post(" + becomes + ");", Fixed("api.Post(" + code + ");", "string amount, string coupon", string.Empty, [(holder, "Voucher")], NoCoupon));

    // Both halves of the rename are made, and each line of the object tells both: the compiler cannot refuse one and leave the other.
    [Fact]
    public void Both_halves_of_a_rename_are_one_fix()
    {
        const string code = "api.Post(new Request\n{\n    Amount = amount,\n    Coupon = coupon,\n});";

        Assert.Equal("api.Post(new Request\n{\n    Amount = amount,\n    Voucher = voucher,\n});", Fixed(code, "string amount, string coupon, string voucher", string.Empty, [NewVoucher], NoCoupon, Voucher));
        var found = Reports(Class(code, "string amount, string coupon, string voucher", string.Empty), [NewVoucher], NoCoupon, Voucher).Where(report => report.Id == FixGenerator.Found).ToLookup(report => report.Properties["change"], report => (report.Properties["start"], report.Properties["text"]));
        Assert.Equal(["7", "10"], Reports(Class(code, "string amount, string coupon, string voucher", string.Empty), [NewVoucher], NoCoupon, Voucher).Where(report => report.Id == FixGenerator.Found).Select(report => report.Properties["line"]!).Distinct().OrderBy(Number));
        Assert.Equal(2, found["0"].Count());
        Assert.Equal(found["0"], found["1"]);
    }

    // An object one of whose changes cannot be made keeps its other lines too.
    [Theory]
    [InlineData("new Request { Coupon = coupon /* theirs */, Amount = amount }", "string amount, string coupon, string customerId")]
    [InlineData("new Request { Coupon = coupon, Amount = amount }", "string amount, string coupon")]
    public void An_object_is_fixed_whole_or_not_at_all(string code, string parameters) =>
        Assert.Null(Fixed("api.Post(" + code + ");", parameters, string.Empty, Customer, NoCoupon));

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
    [InlineData("api.Get(c => c.QueryParameters.Channel = channel);", null)]
    [InlineData("api.Get(c =>\n{\n    c.QueryParameters.SalesChannel = channel;\n    c.QueryParameters.Channel = channel;\n});", "api.Get(c =>\n{\n    c.QueryParameters.SalesChannel = channel;\n});")]
    public void A_parameter_whose_new_name_may_be_one_the_version_adds_stays(string code, string? becomes) =>
        Assert.Equal(becomes, Fixed(code, "string channel", string.Empty, [("Acme.Client.Query", "SalesChannel")], NoChannel));

    // The new parameter is given to this very query, whatever the way the code takes: else the value of the old one is lost.
    [Theory]
    [InlineData("    other.QueryParameters.SalesChannel = channel;\n")]
    [InlineData("    if (channel.Length > 0) { c.QueryParameters.SalesChannel = channel; }\n")]
    [InlineData("    if (channel.Length > 0)\n        c.QueryParameters.SalesChannel = channel;\n")]
    [InlineData("    if (channel.Length > 0) { return; }\n    c.QueryParameters.SalesChannel = channel;\n")]
    [InlineData("    c.QueryParameters.SalesChannel ??= channel;\n")]
    [InlineData("    System.Action later = () => c.QueryParameters.SalesChannel = channel;\n")]
    public void A_new_name_that_may_not_be_given_to_the_query_keeps_the_old_one(string line) =>
        Assert.Null(Fixed("api.Get(c =>\n{\n" + line + "    c.QueryParameters.Channel = channel;\n});", "string channel, Config other", string.Empty, [("Acme.Client.Query", "SalesChannel")], NoChannel));

    // The person's own method takes the same configuration: without it, another of their methods may be the one called.
    [Fact]
    public void A_configuration_given_to_a_method_that_is_not_of_the_client_stays() =>
        Assert.Null(Fixed("Search(c => c.QueryParameters.Channel = channel);", "string channel", "private void Search(System.Action<Config> config) { } private void Search() { }", NoChannel));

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

    // Text of an instance that may be hostile: nothing in it takes the compiler down with it.
    [Fact]
    public void A_guide_nested_out_of_all_proportion_applies_to_nothing()
    {
        var bangs = new string('!', 9_000);
        var objects = string.Concat(Enumerable.Repeat("new(){A=", 1_500)) + "1" + new string('}', 1_500);

        Assert.Null(Fixed("api.Post(new Request { Amount = amount });", ("Acme.Client.Request", "CustomerId", "await client.O.PostAsync(" + bangs + "a, new() {});", "await client.O.PostAsync(" + bangs + "a, new() { CustomerId = 1 });")));
        Assert.Null(Fixed("api.Post(new Request { Amount = amount });", ("Acme.Client.Request", "CustomerId", "await client.O.PostAsync(new() {});", "await client.O.PostAsync(new() { CustomerId = " + objects + " });")));
    }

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
    private static string? Fixed(string statements, string parameters, string member, params (string Type, string Member, string Before, string After)[] changes) => Fixed(statements, parameters, member, [], changes);

    /// <summary>The same, when the version aimed at also adds these members to the client.</summary>
    private static string? Fixed(string statements, string parameters, string member, (string Type, string Member)[] news, params (string Type, string Member, string Before, string After)[] changes)
    {
        var code = Class(statements, parameters, member);
        var edits = Reports(code, news, changes).Where(report => report.Id == FixGenerator.Found).Select(report => report.Properties)
            .Select(edit => new TextChange(TextSpan.FromBounds(Number(edit["start"]), Number(edit["end"])), edit["text"]!)).Distinct().ToList();
        var made = SourceText.From(code).WithChanges(edits).ToString();
        return edits.Count == 0 ? null : made[Class(string.Empty, parameters, member).IndexOf("/**/", StringComparison.Ordinal)..].Split("/**/")[1];
    }

    private static string Class(string statements, string parameters, string member) =>
        "#nullable enable\nusing Acme.Client;\ninternal sealed class Code\n{\n    " + member + "\n    public void Run(Api api" + (parameters.Length == 0 ? string.Empty : ", " + parameters) + ")\n    {/**/" + statements + "/**/}\n}\n";

    private static int Number(string? number) => int.Parse(number!, CultureInfo.InvariantCulture);

    private static List<Diagnostic> Reports(string code, params (string Type, string Member, string Before, string After)[] changes) => Reports(code, [], changes);

    private static List<Diagnostic> Reports(string code, (string Type, string Member)[] news, params (string Type, string Member, string Before, string After)[] changes)
    {
        var token = TestContext.Current.CancellationToken;
        var asked = string.Join('\n', changes.Select((change, rank) => string.Join('\t', rank, change.Type, change.Member, Encoded(change.Before), Encoded(change.After))).Concat(news.Select(added => added.Type + "\t" + added.Member)));
        var compilation = CSharpCompilation.Create("checkout", [CSharpSyntaxTree.ParseText(code, path: "/repo/Code.cs", cancellationToken: token), CSharpSyntaxTree.ParseText(Client, path: "/repo/Client.cs", cancellationToken: token)],
            Framework,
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
