using Foundry.Analyzers;

namespace Foundry.UnitTest.Analyzers;

public sealed class NoElseAnalyzerTests
{
    [Fact]
    public Task An_else_is_reported() => AnalyzerHarness.Verify<NoElseAnalyzer>("""
        class Sign
        {
            int Of(int number)
            {
                if (number < 0)
                {
                    return -1;
                }
                {|FA002:else|}
                {
                    return 1;
                }
            }
        }
        """);

    [Fact]
    public Task An_else_if_is_reported() => AnalyzerHarness.Verify<NoElseAnalyzer>("""
        class Sign
        {
            int Of(int number)
            {
                if (number < 0)
                {
                    return -1;
                }
                {|FA002:else|} if (number == 0)
                {
                    return 0;
                }
                return 1;
            }
        }
        """);

    [Fact]
    public Task A_guard_clause_is_clean() => AnalyzerHarness.Verify<NoElseAnalyzer>("""
        class Sign
        {
            int Of(int number)
            {
                if (number < 0)
                {
                    return -1;
                }
                return 1;
            }
        }
        """);
}
