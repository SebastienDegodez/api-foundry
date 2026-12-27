using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>The contract of an API could not be scored, for a reason nobody expected: its last score stays, and the log names the API.</summary>
public sealed class ContractNotScoredException(ApiName api, Exception reason)
    : Exception($"The contract of {api.Value} could not be scored", reason);
