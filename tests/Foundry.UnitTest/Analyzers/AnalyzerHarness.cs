using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace Foundry.UnitTest.Analyzers;

/// <summary>Runs one analyzer on a source text; markers {|FA00x:...|} name the expected diagnostics.</summary>
internal static class AnalyzerHarness
{
    public static Task Verify<TAnalyzer>(string source)
        where TAnalyzer : DiagnosticAnalyzer, new()
    {
        var test = new CSharpAnalyzerTest<TAnalyzer, DefaultVerifier>
        {
            TestCode = source,
            ReferenceAssemblies = ReferenceAssemblies.Net.Net100,
        };
        return test.RunAsync(TestContext.Current.CancellationToken);
    }
}
