import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
import java2cs  # noqa: E402

DATA = Path(__file__).parent / "testdata" / "java2cs"
KNOWN = {"value", "name", "version", "tokens"}  # record components declared in the files the real run converts together


def snippet(body: str, accessors: set[str] | None = None) -> str:
    source = "package io.github.qa.foundry.domain.shared;\n\nfinal class X {\n   " + body + "\n}\n"
    return java2cs.convert(source, accessors or set())


class RealClasses(unittest.TestCase):
    """Three shared-kernel classes of the Java domain: a record with a factory, a class with streams, a hand-written reader."""

    def check(self, name: str) -> None:
        source = (DATA / f"{name}.java").read_text(encoding="utf-8")
        expected = (DATA / f"{name}.cs.expected").read_text(encoding="utf-8")
        self.assertEqual(expected, java2cs.convert(source, KNOWN))

    def test_record_with_static_factory(self):
        self.check("ApiIdentity")

    def test_class_with_streams_and_list_of(self):
        self.check("DisabledAlgorithms")

    def test_class_with_fields_and_private_methods(self):
        self.check("GlobReader")

    def test_the_conversion_is_deterministic(self):
        source = (DATA / "DisabledAlgorithms.java").read_text(encoding="utf-8")
        self.assertEqual(java2cs.convert(source, KNOWN), java2cs.convert(source, KNOWN))


class StreamOperations(unittest.TestCase):
    """Two hand fixes of the compatibility classes (EP-010-S03), made by the script from now on."""

    def test_reduce_with_an_identity_becomes_aggregate(self):
        self.assertIn("values.Select(item => item.verdict).Aggregate(own, Worst)",
                      snippet("int f() { return values.stream().map(item -> item.verdict).reduce(own, Worst); }"))

    def test_stream_concat_becomes_a_concat_call(self):
        converted = snippet("List<String> f() { return Stream.concat(first.stream(), second(1, 2)).toList(); }")
        self.assertIn("first.Concat(second(1, 2)).ToList()", converted.replace("Second(", "second("))
        self.assertNotIn("TODO(java2cs): Stream", converted)


class Substrings(unittest.TestCase):
    """Java substring takes an end index, C# Substring a length: silently wrong in ValueLikeName (EP-012-S06)."""

    def test_substring_with_an_end_becomes_a_range(self):
        converted = snippet("boolean f(String name) { return digits(name.substring(5, size(1, 2))); }")
        self.assertIn("name[5..Size(1, 2)]", converted.replace("size(", "Size("))
        self.assertNotIn("Substring", converted)

    def test_substring_end_expression_is_parenthesised(self):
        self.assertIn("name[0..(n - 1)]", snippet("String f(String name, int n) { return name.substring(0, n - 1); }"))

    def test_substring_from_a_start_becomes_an_open_range(self):
        self.assertIn("name[(at + 1)..]", snippet("String f(String name, int at) { return name.substring(at + 1); }"))


class Patterns(unittest.TestCase):
    def test_regex_classes_become_java_exact_ascii_forms(self):
        out = snippet('static final Pattern P = Pattern.compile("\\\\bkey\\\\s+\\\\w\\\\d[^\\\\s,]$");')
        self.assertIn(r'new Regex("(?:(?<=[A-Za-z0-9_])(?![A-Za-z0-9_])|(?<![A-Za-z0-9_])(?=[A-Za-z0-9_]))key[ \\t\\n\\x0B\\f\\r]+[a-zA-Z0-9_][0-9][^ \\t\\n\\x0B\\f\\r,]', out)
        self.assertIn(r'(?=(?:\\r\\n|[\\n\\r\\u0085\\u2028\\u2029])?\\z)")', out)

    def test_a_non_space_class_inside_a_class_is_flagged(self):
        self.assertIn("TODO(java2cs): Java regex semantics", snippet('static final Pattern P = Pattern.compile("[\\\\S]+");'))

    def test_package_becomes_a_file_scoped_namespace(self):
        self.assertIn("namespace Foundry.Domain.SharedKernel;", snippet(""))

    def test_imports_map_to_usings(self):
        out = java2cs.convert("package io.github.qa.foundry.application.proposal.port;\n"
                              "import io.github.qa.foundry.domain.shared.Language;\nimport java.util.regex.Pattern;\n"
                              "import java.util.List;\ninterface P {}\n")
        self.assertIn("using System.Text.RegularExpressions;\nusing Foundry.Domain.SharedKernel;", out)
        self.assertNotIn("java.util.List", out)
        self.assertIn("namespace Foundry.Application.Proposal.Port;", out)

    def test_record_becomes_a_sealed_record_and_an_empty_body_a_semicolon(self):
        out = java2cs.convert("package a.b;\npublic record ApiName(String value) {\n}\n")
        self.assertIn("public sealed record ApiName(string Value);", out)

    def test_final_class_becomes_sealed(self):
        self.assertIn("public sealed class Seed", java2cs.convert("package a;\npublic final class Seed {\n}\n"))

    def test_optional_and_boolean_and_string(self):
        out = snippet("Optional<String> find(boolean flag) {\n return Optional.empty();\n }")
        self.assertIn("internal string? Find(bool flag)", out)
        self.assertIn("return null;", out)

    def test_list_of_becomes_a_collection_expression(self):
        self.assertIn("return [a, b];", snippet("List<String> all() {\n return List.of(a, b);\n }"))

    def test_stream_map_to_list_becomes_linq(self):
        out = snippet("List<String> names() {\n return items.stream().map(i -> i.name()).toList();\n }", {"name"})
        self.assertIn("items.Select(i => i.Name).ToList()", out)

    def test_override_is_dropped(self):
        self.assertNotIn("Override", snippet("@Override\n   public String toString() {\n return a;\n }"))

    def test_record_equals_and_hash_code_are_dropped(self):
        out = java2cs.convert("package a;\nrecord R(int x) {\n   @Override\n   public boolean equals(Object o) {\n      return true;\n   }\n}\n")
        self.assertNotIn("Equals", out)

    def test_illegal_argument_becomes_argument_exception(self):
        self.assertIn('throw new ArgumentException("no");', snippet('void f() {\n throw new IllegalArgumentException("no");\n }'))

    def test_getter_becomes_a_property(self):
        out = snippet("public String value() {\n return value;\n }")
        self.assertIn("public string Value => value;", out)

    def test_equals_ignore_case_keeps_its_meaning(self):
        out = snippet("boolean f(String a, String b) {\n return a.equalsIgnoreCase(b);\n }")
        self.assertIn("string.Equals(a, b, StringComparison.OrdinalIgnoreCase)", out)

    def test_is_blank_keeps_the_java_meaning_through_the_shared_kernel(self):
        out = snippet("boolean f(String a) {\n return a == null || a.isBlank();\n }")
        self.assertIn("PlainText.IsBlank(a)", out)
        self.assertNotIn("IsNullOrWhiteSpace", out)

    def test_none_match_is_never_turned_into_all_match(self):
        out = snippet("boolean f(List<String> a) {\n return a.stream().noneMatch(x -> x.isEmpty());\n }")
        self.assertNotIn(".All(", out)
        self.assertIn("TODO(java2cs): NoneMatch", out)

    def test_a_record_component_read_as_a_field_becomes_its_property(self):
        out = java2cs.convert("package a;\nrecord Audited(Origin origin, int line) {\n   public String key() {\n      return origin.key();\n   }\n}\n")
        self.assertIn("Origin.Key()", out)

    def test_string_literals_are_left_alone(self):
        self.assertIn('"List.of(String boolean)"', snippet('String f() { return "List.of(String boolean)"; }'))

    def test_what_it_cannot_do_stays_visible(self):
        out = snippet("int f() { return switch (x) { default -> 1; }; }")
        self.assertIn("TODO(java2cs)", out)
        out = java2cs.convert("package a;\nrecord R(int x) {\n   R {\n      check(x);\n   }\n}\n")
        self.assertIn("TODO(java2cs): compact constructor", out)

    def test_javadoc_becomes_xml_documentation(self):
        out = java2cs.convert("package a;\n/** The {@code x} of {@link Y}. */\nrecord R(int x) {\n}\n")
        self.assertIn('/// <summary>The <c>x</c> of <see cref="Y"/>.</summary>', out)

    def test_enum_constants_with_arguments_keep_a_todo(self):
        out = java2cs.convert('package a;\npublic enum L {\n   FRENCH("fr"), ENGLISH("en");\n   private final String tag;\n}\n')
        self.assertIn("French, English", out)
        self.assertIn("TODO(java2cs): constant arguments", out)

    def test_an_exception_named_without_its_suffix_gets_it_and_its_reason_constant(self):
        out = java2cs.convert('package a;\npublic final class DictionaryNotFound extends RuntimeException {\n'
                              '   public DictionaryNotFound(String name) {\n      super("DictionaryNotFound");\n   }\n}\n')
        self.assertIn("public sealed class DictionaryNotFoundException : Exception", out)
        self.assertIn('public const string Reason = "DictionaryNotFound";', out)
        self.assertIn("public DictionaryNotFoundException(string name) : base(Reason)", out)
        self.assertEqual("DictionaryNotFoundException.cs", java2cs.converted_name(Path("DictionaryNotFound.java"), out))

    def test_an_exception_already_suffixed_keeps_its_name(self):
        out = java2cs.convert('package a;\npublic final class SeedMissingException extends IllegalStateException {\n}\n')
        self.assertIn("class SeedMissingException : InvalidOperationException", out)
        self.assertNotIn("ExceptionException", out)


if __name__ == "__main__":
    unittest.main()
