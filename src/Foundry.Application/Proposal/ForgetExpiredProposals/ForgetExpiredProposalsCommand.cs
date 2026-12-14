using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Command: forget, in every team space, the proposals submitted before its retention (EP-008-S06 AC-03, PRD §11
/// Données, H3).
/// </summary>
public sealed record ForgetExpiredProposalsCommand(PassId PassId);
