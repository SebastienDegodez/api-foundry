using Foundry.Analyzers;

namespace Foundry.UnitTest.Analyzers;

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

    [Fact]
    public Task Field_like_events_count_as_instance_fields() => AnalyzerHarness.Verify<TooManyFieldsAnalyzer>("""
        using System;
        class {|FA001:ThreeEvents|}
        {
            public event EventHandler? First;
            public event EventHandler? Second;
            public event EventHandler? Third;
        }
        """);

    [Fact]
    public Task A_field_like_event_adds_to_the_fields_and_properties() => AnalyzerHarness.Verify<TooManyFieldsAnalyzer>("""
        using System;
        class {|FA001:Mixed|}
        {
            private readonly int first = 1;
            public int Second { get; }
            public event EventHandler? Third;
        }
        """);

    [Fact]
    public Task Static_events_and_static_auto_properties_do_not_count() => AnalyzerHarness.Verify<TooManyFieldsAnalyzer>("""
        using System;
        class StaticState
        {
            public static event EventHandler? Raised;
            public static int Shared { get; set; }
            public static event EventHandler? Other;
            private readonly int first = 1;
            private readonly int second = 2;
        }
        """);

    [Fact]
    public Task Events_with_explicit_accessors_and_computed_properties_hold_no_field() => AnalyzerHarness.Verify<TooManyFieldsAnalyzer>("""
        using System;
        class NoState
        {
            private readonly int first = 1;
            private readonly int second = 2;
            public int Computed => first + second;
            public event EventHandler? Forwarded { add { } remove { } }
        }
        """);

    [Fact]
    public Task An_auto_property_with_a_backing_field_is_counted_once() => AnalyzerHarness.Verify<TooManyFieldsAnalyzer>("""
        class TwoProperties
        {
            public int First { get; set; }
            public int Second { get; init; }
        }
        """);
}
