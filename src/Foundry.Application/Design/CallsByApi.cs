using Foundry.Application.Design.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// The calls of each operation of each API as the sum of one team space tells them, the calls each field of the body of
/// its request appears in (FR-103): a field of a response, or a divergence, is not one Karim sends, and the calls each
/// named service made of it (FR-303).
/// </summary>
internal sealed class CallsByApi : ITrafficSumRecording
{
    private const string Request = "request";

    private readonly Dictionary<ApiIdentity, ApiCalls> apis = [];

    public void Since(CountingSince since)
    {
    }

    public void LastHour(ApiIdentity api, CountedHour hour)
    {
    }

    public ITrafficCountsRecording Api(ApiIdentity api)
    {
        if (!apis.TryGetValue(api, out var calls))
        {
            apis[api] = calls = new ApiCalls();
        }

        return calls;
    }

    public IEnumerable<PublishedApiOperationCalls> Counts() => apis.Select(api => api.Value.Counted(api.Key));

    /// <summary>The counts of one API, gathered by operation.</summary>
    private sealed class ApiCalls : ITrafficCountsRecording
    {
        private readonly Dictionary<OperationKey, int> operations = [];
        private readonly List<(OperationKey Operation, PublishedFieldCallCount Field)> fields = [];
        private readonly List<(OperationKey Operation, PublishedCallerCallCount Caller)> callers = [];

        public void Operation(OperationKey operation, CallCount calls) => operations[operation] = calls.Value;

        public void Field(OperationKey operation, BodyFieldPlace field, CallCount calls)
        {
            if (field.Part == Request)
            {
                fields.Add((operation, new PublishedFieldCallCount(field.Path.Text(), calls.Value)));
            }
        }

        public void Divergence(OperationKey operation, DivergenceKey divergence, CallCount calls)
        {
        }

        public void Caller(OperationKey operation, CallerName caller, CallCount calls) =>
            callers.Add((operation, new PublishedCallerCallCount(caller.Value, calls.Value)));

        public PublishedApiOperationCalls Counted(ApiIdentity api) => new(api,
        [
            .. operations.Select(operation => new PublishedOperationCallCount(
                operation.Key.Value, operation.Value, [.. fields.Where(field => field.Operation == operation.Key).Select(field => field.Field)])
            {
                Callers = [.. callers.Where(caller => caller.Operation == operation.Key).Select(caller => caller.Caller)],
            }),
        ]);
    }
}
