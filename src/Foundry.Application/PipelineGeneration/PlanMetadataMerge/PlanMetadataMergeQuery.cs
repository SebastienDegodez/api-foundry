using Foundry.Domain.Proposal;

namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Query: what merging the proposed APIMetadata file (<paramref name="Proposal"/>, as the export answered it: the
/// dispatchers no APIMetadata file of the API fixes yet) into the API's APIMetadata file <paramref name="Into"/> adds (#626).
/// </summary>
public sealed record PlanMetadataMergeQuery(ProposedFile Proposal, string Into);
