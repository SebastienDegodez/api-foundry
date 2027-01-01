using System.Diagnostics;
using System.Globalization;
using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractCompatibility;
using Foundry.UnitTest.GraphQlChanges;

namespace Foundry.UnitTest.GrpcChanges;

/// <summary>
/// The texts of <c>.proto</c> files: one written badly, too long or that holds itself is refused, never half compared, in bounded time, and
/// its service is still known; the contract a pull request proposes is made of what it changes and of what it leaves.
/// </summary>
public sealed class GrpcFilesTest
{
    private const string Main = "syntax = \"proto3\"; package a.v1; import \"b/money.proto\"; service S { rpc Do (In) returns (In); } message In { b.Money money = 1; }";
    private const string Money = "syntax = \"proto3\"; package b; import \"c/unit.proto\"; message Money { c.Unit unit = 1; }";
    private const string Unit = "syntax = \"proto3\"; package c; enum Unit { EUR = 0; }";

    /// <summary>Far above what a comparison takes, far below what an unbounded one would.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    [Theory]
    [InlineData("syntax = \"proto4\"; ")]
    [InlineData("edition = \"2023\"; ")]
    [InlineData("message M { optional group G = 1 { } } ")]
    [InlineData("message M { string a = 1 } ")]
    [InlineData("message M { string a = x; } ")]
    [InlineData("message M { string a = 99999999999; } ")]
    [InlineData("message M { string a = 0xZ; } ")]
    [InlineData("message M { string a = 09; } ")]
    [InlineData("message M { string a; } ")]
    [InlineData("message M { string a = 1; int32 a = 2; } ")]
    [InlineData("enum E { A = 0; A = 1; } ")]
    [InlineData("service T { rpc A (In) returns (In); rpc A (In) returns (In); } ")]
    [InlineData("service T { rpc A (In) gives (In); } ")]
    [InlineData("message M { reserved 9 to 4; } ")]
    [InlineData("message M { reserved ; } ")]
    [InlineData("message M { string a = 1 [deprecated = true; } ")]
    [InlineData("message M { map<string> a = 1; } ")]
    [InlineData("message 9M { } ")]
    [InlineData("message M { ")]
    [InlineData("option a = \"unclosed; ")]
    [InlineData("anything; ")]
    [InlineData("message M { string a = 99999999999999999999; } ")]
    [InlineData("message M { } /* left open")]
    [InlineData("message M { } \"left open")]
    public void A_file_written_badly_is_never_half_compared_and_its_service_is_known(string part)
    {
        var text = Text("a.v1.S", "package a.v1; service S { rpc Do (In) returns (In); } message In { } " + part);

        Assert.Equal("unavailable", Compared(text, Text("a.v1.S", Main)).Compatibility);
        var identified = new ContractIdentities(ProposedGraphQlPass.Shapes()).Identify(text)!;
        Assert.Equal(("a.v1.S", "a.v1", true, false, false), (identified.Name, identified.Version, identified.OfGrpc, identified.OfGraphQl, identified.OfEvents));
    }

    [Theory]
    [InlineData(";;")]
    [InlineData("option (my.option).deep = { list: [1, 2], text: \"}\" };")]
    [InlineData("option java_package = 'it\\'s';")]
    [InlineData("extend google.protobuf.FieldOptions { optional string rule = 50000; }")]
    [InlineData("import weak \"x.proto\"; /* message { */ // enum {\n")]
    [InlineData("message M { extensions 100 to 199, 500 [declaration = { number: 100 }]; extend M { optional int32 x = 126; } reserved \"a\", \"b\"; ; message N { } enum E { ; option allow_alias = true; A = 010; } oneof o { option (x) = 1; ; string s = 1; } }")]
    [InlineData("service T { ; option deprecated = true; rpc A (stream.In) returns (In) { ; option (http) = { get: \"/v1\" }; } }")]
    [InlineData("message M { .a.v1.In message = 1 [(rule).deprecated = true, packed = false]; }")]
    [InlineData("message M { map a = 1; }")]
    [InlineData("service T { rpc A (stream) returns (stream); }")]
    public void What_a_method_does_not_use_changes_nothing(string part) =>
        Assert.Equal("unchanged", Compared(Text("a.v1.S", "syntax = \"proto3\";" + Plain), Text("a.v1.S", "syntax = \"proto3\";" + part + Plain + part.Replace("M ", "O ", StringComparison.Ordinal).Replace("service T", "service U", StringComparison.Ordinal))).Compatibility);

    private const string Plain = "package a.v1; service S { rpc Do (In) returns (In); } message In { string a = 1; }";

    [Fact]
    public void Messages_that_each_hold_the_next_one_twice_are_read_once()
    {
        static string Doubling(string last) => Service("T0") + string.Concat(Enumerable.Range(0, 2000).Select(level => string.Create(CultureInfo.InvariantCulture,
            $"message T{level} {{ T{level + 1} l = 1; repeated T{level + 1} r = 2; T{level / 2} back = 3; }}\n"))) + $"message T2000 {{ {last} }}";

        var compared = Compared(Text("a.v1.S", Doubling("int32 a = 1;")), Text("a.v1.S", Doubling("int32 a = 2;")));

        Assert.Equal("MESSAGE T2000", Assert.Single(compared.Changes).Operation);
        Assert.Equal(["METHOD Do"], Assert.Single(compared.Reached).Operations);
    }

    [Fact]
    public void Exclusive_choices_and_numbers_reserved_by_thousands_are_compared()
    {
        static string Large(string choice, int from) => Service("T0") + "message T0 { oneof " + choice + " {" + string.Concat(Enumerable.Range(1, 5000).Select(one => string.Create(CultureInfo.InvariantCulture, $" string f{one} = {one};")))
            + " } reserved " + string.Join(", ", Enumerable.Range(0, 5000).Select(one => (from + (one * 2)).ToString(CultureInfo.InvariantCulture))) + "; }";

        var compared = Compared(Text("a.v1.S", Large("g", 10_000)), Text("a.v1.S", Large("h", 10_001)));

        Assert.Equal((5000, 5000), (compared.Changes.Count(change => change.Kind == "regrouped-alike"), compared.Changes.Count(change => change.Kind == "unreserved")));
    }

    [Fact]
    public void Files_beyond_the_bounds_are_refused()
    {
        var nested = string.Concat(Enumerable.Repeat("message M { ", 101)) + string.Concat(Enumerable.Repeat("} ", 101));
        var many = string.Concat(Enumerable.Range(0, 20_001).Select(one => string.Create(CultureInfo.InvariantCulture, $"message M{one} {{}} ")));

        Assert.All([nested, "message M { " + string.Concat(Enumerable.Repeat("message M { ", 200_000)), many, $"message {new string('m', 501)} {{ }}", "//" + new string('x', 3 * 1024 * 1024)], part =>
            Assert.Equal(ContractNotReadableReason.TooLarge, Assert.Throws<ContractNotReadableException>(() => ProposedGraphQlPass.Shapes().Shape(Text("a.v1.S", Plain + part))).Reason));
        Assert.NotNull(ProposedGraphQlPass.Shapes().Shape(Text("a.v1.S", Plain + string.Concat(Enumerable.Repeat("message M { ", 100)) + string.Concat(Enumerable.Repeat("} ", 100)))));
    }

    [Fact]
    public void A_service_its_files_no_longer_declare_has_no_method_left() => Assert.Equal(
        [("METHOD Do", "operation", "removed", "breaking")],
        Compared(Text("a.v1.S", Main, Money, Unit), Text("a.v1.S", Main.Replace("service S", "service T", StringComparison.Ordinal), Money, Unit)).Changes.Select(change => (change.Operation, change.Kind, change.Sign, change.Verdict)));

    [Fact]
    public void The_service_changed_takes_the_place_of_the_one_in_force() =>
        Assert.Equal(Text("a.v1.S", Main + "//", Money, Unit), Proposal("a.v1.S", ("x/s.proto", Main + "//"), ("other.proto", "package z; message Z { }")));

    [Theory]
    [InlineData("protos/b/money.proto")]
    [InlineData("b/money.proto")]
    [InlineData("money.proto")]
    public void A_file_it_imports_takes_the_place_of_the_one_in_force_wherever_the_repository_keeps_it(string path) =>
        Assert.Equal(Text("a.v1.S", Main, Money + "//", Unit), Proposal("a.v1.S", (path, Money + "//")));

    [Fact]
    public void A_file_imported_by_one_it_imports_does_too() => Assert.Equal(Text("a.v1.S", Main, Unit + "//", Money), Proposal("a.v1.S", ("c/unit.proto", Unit + "//")));

    [Fact]
    public void A_file_imported_publicly_is_one_it_imports()
    {
        var changed = Main.Replace("import \"", "import public \"", StringComparison.Ordinal);

        Assert.Equal(Text("a.v1.S", changed, Money + "//", Unit), Proposal("a.v1.S", ("s.proto", changed), ("b/money.proto", Money + "//")));
    }

    // Each team keeps a common.proto of its own in one repository.
    [Theory]
    [InlineData("a/s.proto", "import \"money.proto\";", "a/money.proto", "z/money.proto")]
    [InlineData("x/a/s.proto", "import \"b/money.proto\";", "x/b/money.proto", "w/b/money.proto")]
    [InlineData("x/a/s.proto", "import \"b/money.proto\";", "b/money.proto", "w/b/money.proto")]
    [InlineData("/x/a/s.proto", "import \"b/money.proto\";", "/x/b/money.proto", "/w/b/money.proto")]
    public void An_import_is_the_file_at_its_path_from_a_folder_of_the_contract_rather_than_one_elsewhere_that_ends_alike(string main, string import, string imported, string elsewhere)
    {
        var changed = Main.Replace("import \"b/money.proto\";", import, StringComparison.Ordinal);

        Assert.Equal(Text("a.v1.S", changed, Money + "//", Unit), Proposal("a.v1.S", (elsewhere, Money.Replace("unit = 1", "unit = 9", StringComparison.Ordinal)), (main, changed), (imported, Money + "//")));
    }

    [Fact]
    public void A_file_an_imported_one_imports_is_looked_for_from_its_own_folder() => Assert.Equal(
        Text("a.v1.S", Main + "//", Money + "//", Unit + "//"),
        Proposal("a.v1.S", ("a/c/unit.proto", Unit + "// another"), ("x/s.proto", Main + "//"), ("y/b/money.proto", Money + "//"), ("y/c/unit.proto", Unit + "//")));

    [Fact]
    public void A_file_two_others_import_is_taken_once()
    {
        var main = Main.Replace("service S", "import \"c/unit.proto\"; service S", StringComparison.Ordinal);

        Assert.Equal(
            Text("a.v1.S", main, Unit + "//", Money),
            ProposedGraphQlPass.Shapes().GrpcProposal(new GrpcContractChange(Text("a.v1.S", main, Money, Unit), "a.v1.S", Files(("c/unit.proto", Unit + "//")))));
    }

    [Fact]
    public void Copies_alike_of_the_file_of_the_service_are_one_file()
    {
        var gone = Main.Replace("service S", "service T", StringComparison.Ordinal);

        Assert.Equal(Text("a.v1.S", Main + "//", Money, Unit), Proposal("a.v1.S", ("x/s.proto", Main + "//"), ("y/s.proto", Main + "//")));
        Assert.Equal(Text("a.v1.S", gone, Money, Unit), Proposal("a.v1.S", ("x/s.proto", gone), ("y/s.proto", gone)));
    }

    [Fact]
    public void Files_in_force_that_do_not_declare_the_service_take_none_of_a_change_of_another() => Assert.Null(
        ProposedGraphQlPass.Shapes().GrpcProposal(new GrpcContractChange(Text("a.v1.S", Money), "a.v1.S", Files(("z.proto", "package z; message Z { }")))));

    [Fact]
    public void A_reader_of_another_kind_of_contract_finds_no_service_in_files_nor_proposes_one()
    {
        var identities = new ContractIdentities(new YamlContractShapes());
        var files = Files(("s.proto", Main));

        Assert.Empty(identities.GrpcServices(files));
        Assert.Null(identities.GrpcProposal(new GrpcContractChange(Text("a.v1.S", Main), "a.v1.S", files)));
    }

    [Fact]
    public void A_service_that_holds_more_than_the_fact_limit_is_refused_as_too_large() => Assert.Equal(
        ContractNotReadableReason.TooLarge,
        Assert.Throws<ContractNotReadableException>(() => new GrpcContractShapes(1).Shape(Text("a.v1.S", Main, Money, Unit))).Reason);

    [Fact]
    public void Two_files_an_import_may_be_are_never_told_as_a_change()
    {
        var other = Money.Replace("unit = 1", "unit = 9", StringComparison.Ordinal);

        Assert.Equal("unavailable", Compared(Text("a.v1.S", Main, Money, Unit), Proposal("a.v1.S", ("x/b/money.proto", other), ("y/b/money.proto", Money + "//"))!).Compatibility);
        Assert.Equal("breaking", Compared(Text("a.v1.S", Main, Money, Unit), Proposal("a.v1.S", ("x/b/money.proto", other), ("y/b/money.proto", other))!).Compatibility);
        Assert.Equal("breaking", Compared(Text("a.v1.S", Main, Money, Unit), Proposal("a.v1.S", ("x/b/money.proto", other), ("y/b/money.proto", "package z; message Money { }"))!).Compatibility);
    }

    [Fact]
    public void Two_files_that_declare_the_service_are_never_told_as_a_change()
    {
        var other = Main.Replace("money = 1", "money = 9", StringComparison.Ordinal);

        Assert.Equal("unavailable", Compared(Text("a.v1.S", Main, Money, Unit), Proposal("a.v1.S", ("x/s.proto", other), ("y/s.proto", Main + "//"))!).Compatibility);
    }

    [Fact]
    public void A_file_that_declares_the_same_names_without_the_service_removes_it()
    {
        var gone = Main.Replace("service S", "service T", StringComparison.Ordinal);

        Assert.Equal(Text("a.v1.S", gone, Money, Unit), Proposal("a.v1.S", ("s.proto", gone)));
    }

    [Fact]
    public void The_next_version_brings_its_file_beside_those_in_force()
    {
        var next = Main.Replace("a.v1", "a.v2", StringComparison.Ordinal);

        Assert.Equal(Text("a.v2.S", next, Main, Money, Unit), Proposal("a.v2.S", ("a/v2/s.proto", next)));
        Assert.Null(Proposal("a.v1.S", ("a/v2/s.proto", next)));
    }

    [Theory]
    [InlineData("b/other.proto", Money)]
    [InlineData("xmoney.proto", Money)]
    [InlineData("t.proto", "package a.v1; service T { } message Other { }")]
    [InlineData("t.proto", "package a.v2; message In { }")]
    [InlineData("t.proto", "message { } } service")]
    public void A_file_that_is_none_of_the_service_changes_nothing_of_it(string path, string text) => Assert.Null(Proposal("a.v1.S", (path, text)));

    [Fact]
    public void The_services_of_files_are_known_even_when_these_cannot_be_read()
    {
        var files = Files(("a.proto", "package a.b; service S { rpc { } } message M { service Not { } } service T"), ("b.proto", "service Bare { } ; service S { }"), ("c.proto", "package a.b; /* service Hidden { */ service S { } \"unclosed"));

        Assert.Equal(["a.b.S", "Bare", "S"], ProposedGraphQlPass.Shapes().GrpcServices(files));
    }

    [Theory]
    [InlineData("acme.payments.v1.RefundService", "acme.payments.v1", "v1")]
    [InlineData("payments.v1.RefundService", "payments.v1", "payments.v1")]
    [InlineData("payments.RefundService", "payments", "payments")]
    [InlineData("RefundService", "", "")]
    public void The_version_of_a_service_is_the_one_Microcks_gives_it(string service, string package, string version)
    {
        var text = new GrpcContractText(service, ["a", "b"]);

        Assert.Equal((package, version), (text.Package, text.Version));
        Assert.Equal(text, GrpcContractText.Of(text.Text()));
        Assert.Null(GrpcContractText.Of("syntax = \"proto3\";"));
    }

    [Fact]
    public void A_service_no_catalogue_could_name_is_none()
    {
        static string Of(int length) => $"package a; service {new string('S', length)} {{ }}";

        Assert.Equal(498, Assert.Single(ProposedGraphQlPass.Shapes().GrpcServices(Files(("a.proto", Of(498)), ("b.proto", Of(499))))).Length - 2);
    }

    private static string Service(string type) => $"syntax = \"proto3\"; package a.v1; service S {{ rpc Do ({type}) returns ({type}); }}\n";

    private static string Text(string service, params string[] files) => new GrpcContractText(service, [.. files]).Text();

    private static IReadOnlyList<GrpcContractFile> Files(params (string Path, string Text)[] files) => [.. files.Select(file => new GrpcContractFile(file.Path, file.Text))];

    private static string? Proposal(string service, params (string Path, string Text)[] files) =>
        ProposedGraphQlPass.Shapes().GrpcProposal(new GrpcContractChange(Text("a.v1.S", Main, Money, Unit), service, Files(files)));

    private static ContractCompatibilityViewModel Compared(string current, string proposed)
    {
        var watch = Stopwatch.StartNew();
        var compared = ContractCompatibilityViews.Classify(ProposedGraphQlPass.Shapes(), current, proposed);
        Assert.True(watch.Elapsed < Patience, $"The comparison took {watch.Elapsed}.");
        return compared;
    }
}
