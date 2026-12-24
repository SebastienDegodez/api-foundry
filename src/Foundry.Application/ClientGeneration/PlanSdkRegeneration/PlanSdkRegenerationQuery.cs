using Foundry.Domain.ClientGeneration;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>Query (EP-007): what is to regenerate in the SDK repository of this API, from the last contract imported, or from the one of this reference.</summary>
public sealed record PlanSdkRegenerationQuery(ApiName Api, ContractReference? Reference = null);
