namespace Foundry.UnitTest.Traffic;

/// <summary>
/// The <c>service.name</c> a Collector of the scenarios names a call with, from the first segment of its path: the name
/// of the API whose contract serves it (<c>/pastry/…</c> → <c>api-pastry</c>, API Pastry), which binds its flow to that
/// contract (E2.4). <c>/order</c> is API Pastry's order creation. Any other segment (<c>/carts</c>, <c>/reports</c>…) is
/// served by no contract of the scenarios: its call is named <c>unknown-svc</c>, an unmatched flow. A call without a
/// service reaches no contract.
/// </summary>
internal static class ContractServices
{
    private static readonly Dictionary<string, string> ByFirstSegment = new(StringComparer.Ordinal)
    {
        ["pastry"] = "api-pastry",
        ["payments"] = "payments-api",
        ["orders"] = "order-api",
        ["order"] = "api-pastry",
    };

    /// <summary>The service of the API serving that path; <c>unknown-svc</c>, bound to no contract, for any other.</summary>
    public static string Of(string path) =>
        ByFirstSegment.GetValueOrDefault(path.TrimStart('/').Split('/', '?')[0], "unknown-svc");
}
