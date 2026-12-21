using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ClientGeneration;

/// <summary>Query: the SDK repositories of one API, one per language, for its « SDK » tab (EP-007 AC-01).</summary>
public sealed record ReadApiSdkRepositoriesQuery(ApiName Api);
