using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Listens to the items a proposal tells about and keeps, per operation, the techniques of those that would leave: every
/// item but a rejected or a withdrawn one (E1.13, E4.3).
/// </summary>
internal sealed class TechniquesByOperation : IProposalDescription
{
    private readonly Dictionary<OperationKey, List<TechniqueCode>> techniques = [];

    public void Item(ReviewItemKey key, Provenance provenance, Decision decision)
    {
        if (!decision.Leaves())
        {
            return;
        }

        var code = new TechniqueCode(provenance.Technique());
        var kept = techniques.TryGetValue(key.Operation, out var known) ? known : techniques[key.Operation] = [];
        if (!kept.Contains(code))
        {
            kept.Add(code);
        }
    }

    internal OperationCoverage CoverageOf(OperationKey operation) =>
        new(operation, new ValueList<TechniqueCode>(techniques.TryGetValue(operation, out var kept) ? kept : []));
}
