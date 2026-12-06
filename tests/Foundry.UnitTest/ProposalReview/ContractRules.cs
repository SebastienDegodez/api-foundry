using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.ProposalReview;

/// <summary>
/// The schema of the scenarios' contract, as the steps state it: the paths it requires and the values an enum allows at a
/// path. Stands in for the contract value conformance, which reads a real OpenAPI contract. Port of ContractRules.java.
/// </summary>
internal sealed class ContractRules : IValueConformance
{
    private readonly HashSet<string> required = [];
    private readonly Dictionary<string, List<string>> enums = [];

    public void Require(string path) => required.Add(path);

    public void Limit(string path, IEnumerable<string> allowed) => enums[path] = [.. allowed];

    public ConformanceFindings Judge(ProposedDelivery delivery, ReviewItemKey key, ValueEdit edit)
    {
        var path = edit.Path.Text;
        if (edit.Value.IsEmpty())
        {
            return Found(required.Contains(path) ? ConformanceReason.RequiredField : ConformanceReason.EmptyValue, "");
        }

        var allowed = enums.GetValueOrDefault(path, []);
        var value = edit.Value.Text.Replace("\"", "", StringComparison.Ordinal);
        if (allowed.Count == 0 || allowed.Contains(value))
        {
            return ConformanceFindings.None();
        }

        return Found(ConformanceReason.OutOfEnum, string.Join(", ", allowed));
    }

    private static ConformanceFindings Found(ConformanceReason reason, string detail) =>
        new([new ConformanceFinding(reason, detail)]);
}
