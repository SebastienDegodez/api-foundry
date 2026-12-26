using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>Query: the contract in force of this API, asked by this run of a pipeline (EP-007).</summary>
public sealed record ReadPipelineContractQuery(ApiName Api, WorkflowRun Run);
