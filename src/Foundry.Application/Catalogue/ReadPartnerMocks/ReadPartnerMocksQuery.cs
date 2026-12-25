using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Query: how the mock of each partner company stands for an API (FR-604), as its « Partenaires » tab shows it.</summary>
public sealed record ReadPartnerMocksQuery(ApiName Api);
