using Foundry.Application.ContractAudits;
using Foundry.Domain.Contract;

namespace Foundry.Application.Shared.ContractCompatibility;

/// <summary>
/// Classifies how a proposed contract text changes the current one for its consumers (E1.14, E1.12): both texts read
/// into their shapes by the <see cref="IContractShapes"/> gateway, compared by <c>diff.classifier v1</c>. A text whose
/// shape cannot be read or is too large (<see cref="ContractNotReadableException"/>), or that the classification fails
/// on, gives the compatibility <c>unavailable</c>, so the preview and the pull request still show what they can. Reads
/// nothing else, records nothing.
/// </summary>
public sealed class ClassifyCompatibilityUseCase(IContractShapes shapes)
{
    public ContractCompatibilityViewModel Classify(string current, string proposed)
    {
        try
        {
            return Viewed(CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(proposed)));
        }
        catch (Exception unclassified) when (unclassified is not OutOfMemoryException)
        {
            return new(CompatibilityClassifier.Algorithm.Text(), ContractCompatibilityViewModel.Unavailable, string.Empty, string.Empty, []);
        }
    }

    private static ContractCompatibilityViewModel Viewed(CompatibilityReport report) =>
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
