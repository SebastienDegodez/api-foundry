using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the operations of the version in force of an API, by group, with the arguments a call of each takes (FR-501): <c>foundry call &lt;api&gt;</c>.</summary>
public sealed record ListCallableOperationsQuery(ApiName Api);
