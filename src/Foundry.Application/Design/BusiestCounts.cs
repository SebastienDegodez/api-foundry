using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The counts of each API kept from the team space that counted the most calls of it (FR-103, EP-001-S11): a call two team
/// spaces both counted is never counted twice; at equal calls, the team space told first stays.
/// </summary>
internal sealed class BusiestCounts
{
    private readonly Dictionary<ApiIdentity, (PublishedApiOperationCalls Counts, int Calls)> apis = [];

    /// <summary>Keeps the counts of these APIs where they hold more calls than those kept.</summary>
    public void Keep(IEnumerable<PublishedApiOperationCalls> counted)
    {
        foreach (var api in counted)
        {
            var calls = api.Operations.Sum(operation => operation.Calls);
            if (!apis.TryGetValue(api.Api, out var kept) || calls > kept.Calls)
            {
                apis[api.Api] = (api, calls);
            }
        }
    }

    public IReadOnlyList<PublishedApiOperationCalls> Counts() => [.. apis.Values.Select(kept => kept.Counts)];
}
