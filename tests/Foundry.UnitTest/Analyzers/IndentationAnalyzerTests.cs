using Foundry.Analyzers;

namespace Foundry.UnitTest.Analyzers;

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
    public Task A_condition_in_a_lambda_inside_a_condition_is_reported() => AnalyzerHarness.Verify<IndentationAnalyzer>("""
        using System;
        class Total
        {
            void Run(bool enabled)
            {
                if (enabled)
                {
                    Action action = () =>
                    {
                        {|FA003:if|} (enabled)
                        {
                            return;
                        }
                    };
                    action();
                }
            }
        }
        """);

    [Fact]
    public Task A_condition_in_a_lambda_inside_a_loop_is_reported() => AnalyzerHarness.Verify<IndentationAnalyzer>("""
        using System.Collections.Generic;
        class Total
        {
            void Run(IEnumerable<int> numbers, List<int> kept)
            {
                foreach (var number in numbers)
                {
                    numbers.ToString();
                    new List<int>().ForEach(other =>
                    {
                        {|FA003:if|} (other == number)
                        {
                            kept.Add(other);
                        }
                    });
                }
            }
        }
        """);

    [Fact]
    public Task A_condition_in_an_expression_lambda_chain_of_a_loop_is_reported() => AnalyzerHarness.Verify<IndentationAnalyzer>("""
        using System;
        class Total
        {
            void Run(int[] numbers)
            {
                while (numbers.Length > 0)
                {
                    Func<int, int> twice = value =>
                    {
                        Func<int, int> inner = other =>
                        {
                            {|FA003:switch|} (other)
                            {
                                default:
                                    return other;
                            }
                        };
                        return inner(value);
                    };
                    twice(1);
                }
            }
        }
        """);

    [Fact]
    public Task A_lambda_outside_any_control_statement_has_its_own_level() => AnalyzerHarness.Verify<IndentationAnalyzer>("""
        using System;
        class Total
        {
            void Run(bool enabled)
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
        """);

    [Fact]
    public Task A_local_function_is_a_body_of_its_own() => AnalyzerHarness.Verify<IndentationAnalyzer>("""
        class Total
        {
            void Run(bool enabled)
            {
                if (enabled)
                {
                    void Local(bool again)
                    {
                        if (again)
                        {
                            return;
                        }
                    }
                    Local(true);
                }
            }
        }
        """);
}
