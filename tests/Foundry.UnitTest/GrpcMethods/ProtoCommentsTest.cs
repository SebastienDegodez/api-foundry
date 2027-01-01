using System.Diagnostics;
using Foundry.Infrastructure.ContractCompatibility;

namespace Foundry.UnitTest.GrpcMethods;

/// <summary>Which comment of a <c>.proto</c> file belongs to which part, as <c>protoc</c> attaches them, and the texts read without a failure, each quickly.</summary>
public sealed class ProtoCommentsTest
{
    private const string Head = "syntax = \"proto3\";\npackage acme.v1;\n";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    [Theory]
    [InlineData("// au-dessus\nmessage A {}", "acme.v1", "A", "au-dessus")]
    [InlineData("// un\n// deux\nmessage A {}", "acme.v1", "A", "un\ndeux")]
    [InlineData("/// trois barres\nmessage A {}", "acme.v1", "A", "trois barres")]
    [InlineData("/** un\n * deux\n */\nmessage A {}", "acme.v1", "A", "un\ndeux")]
    [InlineData("/* un\r\n * deux */\r\nmessage A {}", "acme.v1", "A", "un\ndeux")]
    [InlineData("// détaché\n\nmessage A {}", "acme.v1", "A", null)]
    [InlineData("// détaché\n\n// collé\nmessage A {}", "acme.v1", "A", "collé")]
    [InlineData("// lignes\n/* bloc */\nmessage A {}", "acme.v1", "A", "bloc")]
    [InlineData("/* bloc */\n// lignes\nmessage A {}", "acme.v1", "A", "lignes")]
    [InlineData("//\nmessage A {}", "acme.v1", "A", null)]
    [InlineData("message A { // à côté\n}", "acme.v1", "A", "à côté")]
    [InlineData("message A {\n  // champ\n  string x = 1;\n}", "acme.v1.A", "x", "champ")]
    [InlineData("message A {\n  string x = 1; // à côté\n  string y = 2;\n}", "acme.v1.A", "x", "à côté")]
    [InlineData("message A {\n  string x = 1; // à côté\n  string y = 2;\n}", "acme.v1.A", "y", null)]
    [InlineData("message A {\n  // dessus\n  string x = 1; // à côté\n}", "acme.v1.A", "x", "dessus")]
    [InlineData("message A {\n  string x = 1; /* à côté */\n  string y = 2;\n}", "acme.v1.A", "x", "à côté")]
    [InlineData("message A {\n  string x = 1; /* deux */ string y = 2;\n}", "acme.v1.A", "x", null)]
    [InlineData("message A {\n  string x = 1; /* deux */ string y = 2;\n}", "acme.v1.A", "y", "deux")]
    [InlineData("message A {\n  string x = 1; /* un */ /* deux */ string y = 2;\n}", "acme.v1.A", "x", "un")]
    [InlineData("message A {\n  string x = 1; /* un */ /* deux */ string y = 2;\n}", "acme.v1.A", "y", "deux")]
    [InlineData("message A {\n  string x = 1; /* deux\n  lignes */ string y = 2;\n}", "acme.v1.A", "y", "deux\nlignes")]
    [InlineData("message A { /* de x */ string x = 1; }", "acme.v1.A", "x", "de x")]
    [InlineData("message A { string x = 1; /* à côté */ }", "acme.v1.A", "x", "à côté")]
    [InlineData("message A { string x = 1; /* à côté */", "acme.v1.A", "x", "à côté")]
    [InlineData("message A {\n  string x = 1;\n} // fin\nmessage B {}", "acme.v1", "B", null)]
    [InlineData("message A {\n  // table\n  map<string, B> labels = 5;\n}", "acme.v1.A", "labels", "table")]
    [InlineData("message A {\n  // liste\n  repeated acme.v2.B items = 5 [deprecated = true, (own) = {a: \"};\" b: [1]}];\n  // après\n  string x = 1;\n}", "acme.v1.A", "x", "après")]
    [InlineData("message A {\n  oneof choice {\n    // du choix\n    string x = 1;\n  }\n  // dehors\n  string y = 2;\n}", "acme.v1.A", "x", "du choix")]
    [InlineData("message A {\n  oneof choice {\n    string x = 1;\n  }\n  // dehors\n  string y = 2;\n}", "acme.v1.A", "y", "dehors")]
    [InlineData("message A {\n  message B {\n    // dedans\n    string x = 1;\n  }\n}", "acme.v1.A.B", "x", "dedans")]
    [InlineData("message A {\n  // B\n  message B {}\n}", "acme.v1.A", "B", "B")]
    [InlineData("message A {\n  reserved 4, 10 to 12; // gardé\n  reserved \"a; b\";\n  // champ\n  string x = 1;\n}", "acme.v1.A", "x", "champ")]
    [InlineData("message A {\n  // une option\n  option (own) = { a: 1; b { c: 2 } };\n  // champ\n  string x = 1;\n}", "acme.v1.A", "x", "champ")]
    [InlineData("message A {\n  // une option\n  option deprecated = true;\n}", "acme.v1.A", "deprecated", null)]
    [InlineData("message A {\n  string x = 1 // dans la phrase\n  ;\n}", "acme.v1.A", "x", null)]
    [InlineData("// l'énumération\nenum E {\n  // zéro\n  ZERO = 0;\n  option = 1; // un\n}", "acme.v1", "E", "l'énumération")]
    [InlineData("enum E {\n  // zéro\n  ZERO = 0;\n}", "acme.v1.E", "ZERO", "zéro")]
    [InlineData("enum E {\n  option = 1; // un\n}", "acme.v1.E", "option", "un")]
    [InlineData("enum E {\n  // alias\n  option allow_alias = true;\n}", "acme.v1.E", "option", null)]
    [InlineData("enum E {\n  // gardé\n  reserved \"A\";\n}", "acme.v1.E", "reserved", null)]
    [InlineData("// le service\nservice S {\n  // appel\n  rpc Get (A) returns (A);\n}", "acme.v1", "S", "le service")]
    [InlineData("service S {\n  // appel\n  rpc Get (A) returns (stream A);\n}", "acme.v1.S", "Get", "appel")]
    [InlineData("service S {\n  rpc Get (A) returns (A) { // à côté\n    option (own) = { get: \"/v1/{name}\" };\n  }\n  // suite\n  rpc Put (A) returns (A);\n}", "acme.v1.S", "Get", "à côté")]
    [InlineData("service S {\n  rpc Get (A) returns (A) {\n    option (own) = { get: \"/v1/{name}\" };\n  }\n  // suite\n  rpc Put (A) returns (A);\n}", "acme.v1.S", "Put", "suite")]
    [InlineData("service S {\n  // une option\n  option deprecated = true;\n}", "acme.v1.S", "deprecated", null)]
    [InlineData("extend google.protobuf.FieldOptions {\n  // extension\n  string own = 5000;\n}\n// après\nmessage A {}", "acme.v1", "A", "après")]
    [InlineData("extend google.protobuf.FieldOptions {\n  // extension\n  string own = 5000;\n}", "acme.v1.google.protobuf.FieldOptions", "own", null)]
    [InlineData("message A {\n  // autre chose\n  string s = 1 [default = \"// \\\" pas un commentaire\"]; // vrai\n}", "acme.v1.A", "s", "autre chose")]
    [InlineData("message A {\n  string s = 1 [default = '// \\' pas un commentaire']; // vrai\n}", "acme.v1.A", "s", "vrai")]
    public void A_comment_belongs_to_the_part_it_is_above_or_beside(string text, string holder, string name, string? comment) =>
        Assert.Equal(comment, ProtoComments.Of([Head + text]).Of(holder, name));

    [Fact]
    public void Each_file_is_read_under_its_own_package_and_the_first_comment_of_a_part_stays()
    {
        var comments = ProtoComments.Of(["// sans paquet\nmessage A {}", "package b;\n// de b\nmessage A {}\n", "package b;\n// encore\nmessage A {}\n// un autre\nmessage B {}"]);

        Assert.Equal(("sans paquet", "de b", "un autre"), (comments.Of(string.Empty, "A"), comments.Of("b", "A"), comments.Of("b", "B")));
        Assert.Equal("sans nom", ProtoComments.Of(["package;\n// sans nom\nmessage A {}"]).Of(string.Empty, "A"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("/")]
    [InlineData("//")]
    [InlineData("/* sans fin")]
    [InlineData("\"sans fin")]
    [InlineData("\"sans fin \\")]
    [InlineData("}}} ; ]] {{ = message")]
    [InlineData("message { oneof { enum { service { rpc { x = 1; } } } } }")]
    public void A_text_no_one_can_read_gives_nothing_and_never_fails(string text) => Assert.Null(ProtoComments.Of([text]).Of(string.Empty, "x"));

    [Fact]
    public void A_name_no_page_could_show_and_a_message_nested_too_deep_give_nothing_of_what_they_hold()
    {
        var (long_, deep) = (new string('A', 500), string.Concat(Enumerable.Repeat("message A {\n", 101)));

        Assert.Null(ProtoComments.Of([$"message {long_} {{\n// champ\nstring x = 1;\n}}"]).Of(long_, "x"));
        Assert.Null(ProtoComments.Of([deep + "// champ\nstring x = 1;"]).Of(string.Join('.', Enumerable.Repeat("A", 101)), "x"));
        Assert.Equal("champ", ProtoComments.Of([deep[..^12] + "// champ\nstring x = 1;"]).Of(string.Join('.', Enumerable.Repeat("A", 100)), "x"));
    }

    [Theory]
    [InlineData("// a\n")]
    [InlineData("/* a */ ")]
    [InlineData("message A {")]
    [InlineData("message A { string x = 1; // a\n }")]
    [InlineData("; /* a */ b")]
    [InlineData("\"a\"")]
    [InlineData("[")]
    [InlineData("/")]
    public void Three_million_characters_are_read_quickly(string repeated)
    {
        var text = string.Concat(Enumerable.Repeat(repeated, 3_000_000 / repeated.Length));
        var watch = Stopwatch.StartNew();

        ProtoComments.Of([text]);

        Assert.InRange(watch.Elapsed, TimeSpan.Zero, Patience);
    }
}
