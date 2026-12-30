using Foundry.Application.ContractAudits.Published;
using Foundry.Domain.Contract;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The published view of a classified contract change (E1.14): the report of <c>diff.classifier v1</c> as the plain record
/// <see cref="ContractCompatibilityViewModel"/>, and the one classification both the use case and the Contract governance
/// implementation of the published query delegate to. Reads only what its <see cref="IContractShapes"/> port reads; records nothing.
/// </summary>
internal static class ContractCompatibilityViews
{
    /// <summary>
    /// The report of both texts, none when one of them cannot be read or is too large, or the classification fails for any
    /// other reason: the caller decides what that means, never a guess.
    /// </summary>
    internal static CompatibilityReport? Report(IContractShapes shapes, string current, string proposed)
    {
        try
        {
            return CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(proposed));
        }
        catch (Exception unclassified) when (unclassified is not OutOfMemoryException)
        // Stryker disable once Block : an emptied catch ends the method on the default return Stryker adds, null, as this one does
        {
            return null;
        }
    }

    internal static ContractCompatibilityViewModel Classify(IContractShapes shapes, string current, string proposed) =>
        Report(shapes, current, proposed) is { } report ? Of(report) : Unavailable();

    internal static ContractCompatibilityViewModel Of(CompatibilityReport report) =>
        new(
            CompatibilityClassifier.Algorithm.Text(),
            report.Compatibility.Identifier,
            report.Current.Text,
            report.Suggested?.Text ?? string.Empty,
            [.. report.Changes.Values.Select(Viewed)])
        {
            NotCompared = [.. report.Changes.NotCompared.Values.Select(Uncompared)],
            Reached = [.. report.Reached.Select(type => new ReachedTypeViewModel(type.Type, type.Operations))],
        };

    private static UncomparedPlaceViewModel Uncompared(ShapeFact fact) =>
        new(fact.Place.Operation, fact.Place.Part, fact.Place.Location, fact.Facet.Kind.Identifier, fact.Facet.Value);

    private static ContractCompatibilityViewModel Unavailable() =>
        new(CompatibilityClassifier.Algorithm.Text(), ContractCompatibilityViewModel.Unavailable, string.Empty, string.Empty, []);

    private static CompatibilityChangeViewModel Viewed(ClassifiedChange classified) =>
        new(
            classified.Change.Fact.Place.Operation,
            classified.Change.Fact.Place.Part,
            classified.Change.Fact.Place.Location,
            classified.Change.Fact.Facet.Kind.Identifier,
            classified.Change.Fact.Facet.Shown(),
            classified.Change.Sign.Identifier(),
            classified.Verdict.Identifier());
}
