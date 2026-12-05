namespace Foundry.Analyzers.Tests;

public sealed class TooManyFieldsAnalyzerTests
{
    [Fact]
    public Task A_class_with_three_fields_is_reported() => AnalyzerHarness.Verify<TooManyFieldsAnalyzer>("""
        class {|FA001:ThreeFields|}
        {
            private readonly int first = 1;
            private readonly int second = 2;
            private readonly int third = 3;
        }
        """);

    [Fact]
    public Task A_record_with_three_components_is_reported() => AnalyzerHarness.Verify<TooManyFieldsAnalyzer>("""
        record {|FA001:ThreeComponents|}(string Technique, string Algorithm, string Scenario);
        """);

    [Fact]
    public Task Auto_properties_count_as_fields() => AnalyzerHarness.Verify<TooManyFieldsAnalyzer>("""
        class {|FA001:ThreeProperties|}
        {
            public int First { get; }
            public int Second { get; }
            public int Third { get; }
        }
        """);

    [Fact]
    public Task A_class_with_two_fields_is_clean() => AnalyzerHarness.Verify<TooManyFieldsAnalyzer>("""
        class TwoFields
        {
            private readonly int first = 1;
            private readonly int second = 2;
        }
        """);

    [Fact]
    public Task Static_fields_and_constants_do_not_count() => AnalyzerHarness.Verify<TooManyFieldsAnalyzer>("""
        class StaticFields
        {
            private const int Limit = 3;
            private static readonly int Shared = 1;
            private static readonly int Other = 2;
            private readonly int first = 1;
            private readonly int second = 2;
        }
        """);
}
