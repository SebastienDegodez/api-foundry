using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.PipelineGeneration;

/// <summary>
/// Query: what merging the proposed APIMetadata file (<paramref name="Proposal"/>, as the export answered it: the
/// dispatchers no APIMetadata file of the API fixes yet) into the API's APIMetadata file <paramref name="Into"/> adds (#626),
/// for the contract's API <paramref name="Api"/>.
/// </summary>
public sealed record PlanMetadataMergeQuery(ApiIdentity Api, ProposedFile Proposal, string Into);
