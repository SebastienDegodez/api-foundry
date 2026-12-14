using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Shared.Contract;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Implemented by the published query <see cref="IContractCompatibilities"/> (E1.14, E1.12): both texts read into their shapes by
/// <see cref="IContractShapes"/>, compared by <c>diff.classifier v1</c>. A text whose shape cannot be read or is too large,
/// or that the classification fails on, gives the compatibility <c>unavailable</c>. Reads nothing else, records nothing.
/// No entry point: the composition root registers it.
/// </summary>
public sealed class ContractCompatibilities(IContractShapes shapes) : IContractCompatibilities
{
    public ContractCompatibilityViewModel Classify(string current, string proposed) =>
        ContractCompatibilityViews.Classify(shapes, current, proposed);

    public ValueTask<ContractCompatibilityViewModel> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Classify(current, proposed));
    }
}
