using System.Runtime.ExceptionServices;

namespace Foundry.UnitTest.ApiOwnerships;

/// <summary>
/// Runs a 1 000-level nesting test on a thread with a large stack. The reader recurses once per level: on the test host's
/// own thread that fits, but Stryker's instrumented build adds frames to each level and the overflow kills the test host
/// for every mutant.
/// </summary>
internal static class DeepStack
{
    private const int StackBytes = 64 * 1024 * 1024;

    public static void Run(Action test)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(
            () =>
            {
                try
                {
                    test();
                }
                catch (Exception exception)
                {
                    failure = ExceptionDispatchInfo.Capture(exception);
                }
            },
            StackBytes);
        thread.Start();
        thread.Join();
        failure?.Throw();
    }
}
