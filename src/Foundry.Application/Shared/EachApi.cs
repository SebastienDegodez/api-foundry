using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>What a pass of the catalogue does for each API, one after the other.</summary>
internal static class EachApi
{
    /// <summary>
    /// Does it for every API: whatever fails for one, the others are done, and the failures are thrown together at the end, each
    /// naming its API. A stop of the host stops there.
    /// </summary>
    internal static async Task DoAsync(IReadOnlyList<ApiIdentity> apis, Func<ApiIdentity, Task> step, Func<ApiName, Exception, Exception> failed)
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
                failures.Add(failed(api.Name, reason));
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(failures);
        }
    }
}
