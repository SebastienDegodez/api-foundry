namespace Foundry.Application.ContractAudits.Published;

/// <summary>
/// Published query interface of Contract governance (FR-301, E1.14): how a proposed contract text changes the one in force for
/// its consumers, classified by <c>diff.classifier v1</c>, as a plain record. Synchronous while the downstream port it serves
/// is. Implemented by ContractCompatibilities.
/// </summary>
public interface IContractCompatibilities
{
    /// <summary>Unavailable when a text cannot be read or classified: never a refusal.</summary>
    ContractCompatibilityViewModel Classify(string current, string proposed);

    /// <summary>The async twin of <see cref="Classify"/>: the same classification.</summary>
    ValueTask<ContractCompatibilityViewModel> ClassifyAsync(string current, string proposed, CancellationToken cancellationToken);
}
