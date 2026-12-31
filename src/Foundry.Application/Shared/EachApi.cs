namespace Foundry.Application.Shared;

/// <summary>What a pass of the catalogue does for each API, one after the other.</summary>
internal static class EachApi
{
    /// <summary>
    /// Does it for every API: whatever fails for one, the others are done, and the failures are thrown together at the end, each
    /// naming its API. A stop of the host stops there.
    /// </summary>
    internal static async Task DoAsync<T>(IEnumerable<T> apis, Func<T, Task> step, Func<T, Exception, Exception> failed)
    {
        var failures = new List<Exception>();
        foreach (var api in apis)
        {
            try
            {
                await step(api);
            }
            catch (Exception reason) when (reason is not (OperationCanceledException or OutOfMemoryException))
            {
                failures.Add(failed(api, reason));
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(failures);
        }
    }
}
