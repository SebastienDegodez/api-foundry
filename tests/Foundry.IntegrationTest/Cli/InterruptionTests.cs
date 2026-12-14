using Foundry.Cli;

namespace Foundry.IntegrationTest.Cli;

/// <summary>
/// Ctrl+C in a pipeline: the run is cancelled through its token instead of being killed, and it ends with the interrupted exit
/// code <c>130</c> (the shell's 128 plus SIGINT, <see cref="ExitCode.Interrupted"/>) without running its command.
/// </summary>
public sealed class InterruptionTests
{
    private const string OrderApi = "reference/order-api-1.3-audit/order-api.yaml";

    [Fact]
    public async Task A_run_cancelled_by_Ctrl_C_before_its_command_starts_exits_130_and_prints_nothing()
    {
        using var interrupt = new CancellationTokenSource();
        interrupt.Cancel();
        using var output = new StringWriter();
        using var errors = new StringWriter();

        var exitCode = await FoundryCli.RunAsync(["audit", "--contract", OrderApi], output, errors, CliRun.English, CliRun.Workspace, interrupt.Token);

        Assert.Equal(130, exitCode);
        Assert.Equal(string.Empty, output.ToString());
        Assert.Equal(string.Empty, errors.ToString());
    }

    [Fact]
    public async Task A_run_whose_token_is_not_cancelled_runs_its_command_as_before()
    {
        using var interrupt = new CancellationTokenSource();
        using var output = new StringWriter();
        using var errors = new StringWriter();

        var exitCode = await FoundryCli.RunAsync(["audit", "--contract", OrderApi], output, errors, CliRun.English, CliRun.Workspace, interrupt.Token);

        Assert.Equal(2, exitCode);
        Assert.Contains("4 findings: 2 errors, 2 warnings", output.ToString(), StringComparison.Ordinal);
    }
}
