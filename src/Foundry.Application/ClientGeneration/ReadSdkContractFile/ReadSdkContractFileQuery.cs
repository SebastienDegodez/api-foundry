using Foundry.Domain.ClientGeneration;

namespace Foundry.Application.ClientGeneration;

/// <summary>Query (EP-007): the text of the contract of this repository at this commit, for the SDK of this API; asked by this run of a CI, or by the signed-in person without one.</summary>
public sealed record ReadSdkContractFileQuery(SdkTarget Target, PipelineRun? Run, ContractReference Reference);
