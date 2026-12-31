using Foundry.Domain.Design;
using Foundry.Domain.Proposal;

namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Query: what merging the proposed APIExamples file (<paramref name="Proposal"/>, as the export answered it) into the
/// API's examples file <paramref name="MergeInto"/> adds, for the contract read (E1.6); with no file to merge into, every
/// proposed example is new and nothing is merged.
/// </summary>
public sealed record PlanExamplesMergeQuery(IExampleContract Contract, ProposedFile Proposal, string? MergeInto);
