using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Command: one pass writes the mocks of the partner companies (FR-604), as the host asks at its interval.</summary>
public sealed record ProjectPartnerMocksCommand(PassId Pass);
