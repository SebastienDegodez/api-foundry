using Foundry.Application.ContractAudits.Published;

namespace Foundry.Application.ContractScores;

/// <summary>Why no score reads a contract: what is wrong with its text, or the other document it refers to; neither when nothing more is known.</summary>
public sealed record ContractFlaw(ContractNotReadableReason? Reason, string? Reference);
