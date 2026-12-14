using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.Contract;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// The implementation of <see cref="IContractCompatibilities"/> (E1.14, E1.12): both texts read into their shapes by
/// <see cref="IContractShapes"/>, compared by <c>diff.classifier v1</c>. A text whose shape cannot be read or is too large
/// (<see cref="Shared.ContractAudits.ContractNotReadableException"/>), or that the classification fails on, gives the
/// compatibility <c>unavailable</c>. Reads nothing else, records nothing. No entry point: the composition root registers it.
/// </summary>
public sealed class ContractCompatibilities(IContractShapes shapes) : IContractCompatibilities
{
    public ContractCompatibilityViewModel Classify(string current, string proposed)
    {
        try
        {
            return ContractCompatibilityViews.Of(CompatibilityClassifier.Classify(shapes.Shape(current), shapes.Shape(proposed)));
        }
        catch (Exception unclassified) when (unclassified is not OutOfMemoryException)
        {
            return new(CompatibilityClassifier.Algorithm.Text(), ContractCompatibilityViewModel.Unavailable, string.Empty, string.Empty, []);
        }
    }
}
