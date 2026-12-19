namespace Foundry.Application.Catalogue;

/// <summary>
/// The contract / traffic divergences of an API on its page (EP-001-S24, FR-102, NFR-02, NFR-03): those of the API, dated
/// as on its card, and, for each operation of the version in force the counts cover, its breaking and non-breaking
/// divergences and how many of them its team accepted. Numbers and a date only: never a value of the traffic, a score nor a
/// verdict.
/// </summary>
public sealed record ApiDivergencesViewModel(CatalogueDivergencesViewModel Api, IReadOnlyList<OperationDivergencesViewModel> Operations)
{
    /// <summary>No traffic observed: neither counts nor date.</summary>
    public static ApiDivergencesViewModel NotObserved { get; } = new(CatalogueDivergencesViewModel.NotObserved, []);
}

/// <summary>The divergences of one operation: how the page names it, its key, its breaking and non-breaking divergences, and how many of them its team accepted.</summary>
public sealed record OperationDivergencesViewModel(string Operation, string Key, int Breaking, int NonBreaking, int Accepted);
