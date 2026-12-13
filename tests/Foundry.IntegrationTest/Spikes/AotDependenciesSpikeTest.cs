using System.Reflection;

namespace Foundry.IntegrationTest.Spikes;

/// <summary>
/// The dependency spike (spikes/AotDependencies) on the JIT runtime: the checks that <c>scripts/aot-check.sh</c> runs on
/// the Native AOT build of the spike (OpenAPI, YAML, JSON Schema, Gherkin, gRPC and JwtBearer servers, the command line,
/// SQLite and Dapper.AOT, Foundry's adapters and its stores in SQLite) pass here too, so that a check that would fail for
/// a reason other than Native AOT is caught by the test suite, and the spike's code is measured like the rest.
/// </summary>
public sealed class AotDependenciesSpikeTest
{
    [Fact]
    public async Task Every_check_of_the_dependency_spike_passes_on_the_JIT_runtime()
    {
        // The spike's types are internal: its entry point is reached through its assembly, as the runtime reaches it.
        var entryPoint = Assembly.Load(new AssemblyName("AotDependencies")).EntryPoint!;

        // Without argument, the spike finds the repository root above the test's folder, as it does above its own.
        var exitCode = await Task.Run(() => (int)entryPoint.Invoke(null, [Array.Empty<string>()])!);

        Assert.True(exitCode == 0, "a check of the dependency spike failed: see the FAIL line of the test output, or run scripts/aot-check.sh");
    }
}
