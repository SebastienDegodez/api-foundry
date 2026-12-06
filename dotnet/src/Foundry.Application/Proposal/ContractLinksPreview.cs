using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Read Model: the addition of <c>links</c> proposed to the contract for the links deduced from traffic that the built
/// workflows chain (E3.7, E1.15): the contract's file name, the links proposed and those refused, the line diff of the patch
/// and the SHA-256 of the patched contract, what its download must still hold. Empty, without link, when none is proposed.
/// </summary>
public sealed record ContractLinksPreview(
    string File,
    ValueList<ScenarioWorkflows.DeducedLinkView> Links,
    ValueList<ScenarioWorkflows.DeducedLinkView> Refused,
    int AddedLines,
    int RemovedLines,
    ValueList<DeliveryPreviewViewModel.DiffLine> Diff,
    string Digest)
{
    /// <summary>No link proposed.</summary>
    internal static ContractLinksPreview None() => new(string.Empty, [], [], 0, 0, [], string.Empty);
}
