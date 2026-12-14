using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;

namespace Foundry.Application.Shared.Contract;

/// <summary>
/// The published view of a classified contract change (E1.14): the report of <c>diff.classifier v1</c> as the plain record
/// <see cref="ContractCompatibilityViewModel"/>. Pure: reads nothing, records nothing.
/// </summary>
public static class ContractCompatibilityViews
{
    public static ContractCompatibilityViewModel Of(CompatibilityReport report) =>
        new(
            CompatibilityClassifier.Algorithm.Text(),
            report.Compatibility.Identifier,
            report.Current.Text,
            report.Suggested?.Text ?? string.Empty,
            [.. report.Changes.Values.Select(Viewed)]);

    private static CompatibilityChangeViewModel Viewed(ClassifiedChange classified) =>
        new(
            classified.Change.Fact.Place.Operation,
            classified.Change.Fact.Place.Part,
            classified.Change.Fact.Place.Location,
            classified.Change.Fact.Facet.Kind.Identifier,
            classified.Change.Fact.Facet.Value,
            classified.Change.Sign.Identifier(),
            classified.Verdict.Identifier());
}
