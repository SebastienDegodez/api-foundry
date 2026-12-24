using Foundry.IntegrationTest.Cli;

namespace Foundry.IntegrationTest.ClientGeneration;

/// <summary>
/// The steps <c>dotnet tool restore</c> of the CIs the tests run, one at a time: on a machine that does not hold the tool yet, two
/// restores of the same one at once both write it in the package folder of the user, and one of them fails (« The process cannot
/// access the file … .nupkg »). A real CI runs one per machine; the test classes run several here.
/// </summary>
internal static class ToolRestores
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    /// <summary>Runs this step, alone when it restores tools.</summary>
    public static async Task<ProcessRun> RunAsync(string command, Func<Task<ProcessRun>> run, CancellationToken token)
    {
        if (!command.Contains("dotnet tool restore", StringComparison.Ordinal))
        {
            return await run();
        }

        await Gate.WaitAsync(token);
        try
        {
            return await run();
        }
        finally
        {
            Gate.Release();
        }
    }
}
