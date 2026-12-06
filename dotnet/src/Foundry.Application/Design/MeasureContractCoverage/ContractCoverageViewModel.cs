using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Read model of <see cref="MeasureContractCoverageUseCase"/> (E2.18, E2.10): the window the traffic covers, in whole days
/// and in whole hours, never longer than what was observed, and for each contract the team space owns or shares the
/// operations it documents that no call matched, the operations and query parameters the calls used that it does not
/// document, and what was not listed; the sources that did not answer; at most <see cref="MostApis"/> contracts, the
/// others counted in <see cref="ApisLeftOut"/> (§11 Données). No score, no alert.
/// </summary>
public sealed record ContractCoverageViewModel(
    long WindowDays, long WindowHours, ValueList<ContractCoverageViewModel.ApiCoverage> Apis, int ApisLeftOut, ValueList<string> Unreached)
{
    /// <summary>The contracts one answer measures at most, the others counted.</summary>
    public const int MostApis = 100;

    /// <summary>An operation nobody called is never reported (E2.10).</summary>
    public const string NotReported = "not-reported";

    /// <summary>The action of an undocumented operation: its addition, shown, never written.</summary>
    public const string ProposeAddition = "propose-addition";

    /// <summary>The omission of a contract whose measure failed: nothing of it is listed.</summary>
    public const string Unmeasured = "unmeasured";

    /// <summary>The coverage of one contract: the calls that counted for it, none meaning no traffic observed, and its findings.</summary>
    public sealed record ApiCoverage(
        string ApiName,
        string ApiVersion,
        string Source,
        int Calls,
        ValueList<UnobservedView> Unobserved,
        ValueList<UndocumentedOperationView> Undocumented,
        ValueList<UndocumentedParameterView> Parameters,
        ValueList<OmittedView> Omitted);

    /// <summary>A documented operation no call matched: <c>DELETE /orders/{orderId}</c>.</summary>
    public sealed record UnobservedView(string Operation, string Impact);

    /// <summary>
    /// An operation the calls of a bound flow used and the contract does not document: its method, the pattern of its path
    /// and its status, its path parameters, its calls, the response status most of them got (<c>200</c> when none was
    /// readable) and its action.
    /// </summary>
    public sealed record UndocumentedOperationView(
        string Method, string Pattern, string Status, ValueList<string> Parameters, int Calls, string Response, string Action);

    /// <summary>A query parameter an operation does not declare: the calls that carried it, of the calls of the operation.</summary>
    public sealed record UndocumentedParameterView(string Operation, string Name, int Calls, int Of);

    /// <summary>What was not listed, by kind (<c>withheld-parameter</c>), and how much.</summary>
    public sealed record OmittedView(string Kind, int Count);
}
