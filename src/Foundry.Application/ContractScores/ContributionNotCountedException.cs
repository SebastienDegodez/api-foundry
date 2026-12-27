using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>What Foundry and Microcks add to an API could not be counted, for a reason nobody expected: what was kept stays, and the log names the API.</summary>
public sealed class ContributionNotCountedException(ApiName api, Exception reason)
    : Exception($"What Foundry and Microcks add to {api.Value} could not be counted", reason);
