using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>Command: one pass brings the sandbox repository to the mocks last written for the partner companies (FR-604), as the host asks after having written them.</summary>
public sealed record PublishPartnerMocksCommand(PassId Pass);
