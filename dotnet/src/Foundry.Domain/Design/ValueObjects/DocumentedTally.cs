using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The calls of each operation of the contract that some call matched, and the query parameters they carried that it does
/// not declare (E2.18).
/// </summary>
internal sealed class DocumentedTally
{
    internal const int Rows = 100;

    private readonly Dictionary<OperationKey, int> calls = [];
    private readonly ParameterTally parameters;

    internal DocumentedTally(HiddenParameters hidden)
    {
        parameters = new ParameterTally(hidden);
    }

    internal void Observe(ContractOperation operation, ObservedCall call, CoverageOmissions omissions)
    {
        calls[operation.Operation] = calls.GetValueOrDefault(operation.Operation) + 1;
        parameters.Add(
            operation.Operation, operation.Specification.Request.Parameters, QueryNames.Of(call.Request.Input.Query), omissions);
    }

    /// <summary>The operations no call matched, in contract order, at most <see cref="Rows"/>, the others counted.</summary>
    internal ValueList<OperationKey> Unobserved(IReadOnlyList<OperationKey> operations, CoverageOmissions omissions)
    {
        var unobserved = operations.Where(operation => !calls.ContainsKey(operation)).ToList();
        omissions.Add(CoverageOmission.Unobserved, Math.Max(0, unobserved.Count - Rows));
        return [.. unobserved.Take(Rows)];
    }

    /// <summary>The calls that matched an operation of the contract.</summary>
    internal int Calls() => calls.Values.Sum();

    internal ValueList<UndocumentedParameter> Parameters() => [.. parameters.Parameters(calls)];
}
