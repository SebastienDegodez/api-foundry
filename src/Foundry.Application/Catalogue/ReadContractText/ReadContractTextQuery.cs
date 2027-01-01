using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: a part of the text of the contract in force of an API, for the agent that proposes a change of it (FR-204).</summary>
public sealed record ReadContractTextQuery(ApiName Api, ExcerptAsked Asked);
