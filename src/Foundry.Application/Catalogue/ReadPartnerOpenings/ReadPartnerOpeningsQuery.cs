using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: the partner companies an API is open to, and the decisions that opened or closed it (FR-601), as its page shows them.</summary>
public sealed record ReadPartnerOpeningsQuery(ApiName Api);
