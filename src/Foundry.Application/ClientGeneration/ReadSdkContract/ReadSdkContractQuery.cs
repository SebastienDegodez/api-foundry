using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>Query (EP-007): which contract the SDK of this API is generated from, the last one imported, or the one of this reference; asked by this run of a CI, or by the signed-in person without one.</summary>
public sealed record ReadSdkContractQuery(SdkTarget Target, PipelineRun? Run, ContractReference? Reference = null);
