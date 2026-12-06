using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>Query: the Microcks test to run for an operation whose implementation a person judged suspect (E2.10).</summary>
public sealed record ProposeMicrocksTestQuery(TeamSpaceId TeamSpaceId, ApiIdentity Api, OperationKey Operation);
