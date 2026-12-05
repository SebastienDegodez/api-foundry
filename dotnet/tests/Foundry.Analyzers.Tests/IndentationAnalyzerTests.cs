namespace Foundry.Analyzers.Tests;

public sealed class IndentationAnalyzerTests
{
    [Fact]
    public Task A_loop_inside_a_condition_is_reported() => AnalyzerHarness.Verify<IndentationAnalyzer>("""
        class Total
        {
            int Of(int[] numbers, bool enabled)
            {
                var total = 0;
                if (enabled)
                {
                    {|FA003:foreach|} (var number in numbers)
                    {
                        total += number;
                    }
                }
                return total;
            }
        }
        """);

    [Fact]
    public Task A_condition_inside_a_loop_inside_a_condition_is_reported_once_per_inner_statement() =>
        AnalyzerHarness.Verify<IndentationAnalyzer>("""
        class Total
        {
            int Of(int[] numbers, bool enabled)
            {
                var total = 0;
                if (enabled)
                {
                    {|FA003:foreach|} (var number in numbers)
                    {
                        {|FA003:if|} (number > 0)
                        {
                            total += number;
                        }
                    }
                }
                return total;
            }
        }
        """);

    [Fact]
    public Task A_single_level_is_clean() => AnalyzerHarness.Verify<IndentationAnalyzer>("""
        class Total
        {
            int Of(int[] numbers)
            {
                var total = 0;
                foreach (var number in numbers)
                {
                    total += number;
                }
                if (total < 0)
                {
                    return 0;
                }
                return total;
            }
        }
        """);

    [Fact]
    public Task A_lambda_body_starts_a_new_level() => AnalyzerHarness.Verify<IndentationAnalyzer>("""
        using System;
        class Total
        {
            void Run(bool enabled)
            {
                if (enabled)
                {
                    Action action = () =>
                    {
                        if (enabled)
                        {
                            return;
                        }
                    };
                    action();
                }
            }
        }
        """);
}
