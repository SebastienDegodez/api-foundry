using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractScores;

/// <summary>The contract of an API could not be scored at this pass, for a reason nobody expected: its last score stays, and the log names the API.</summary>
public sealed class ContractNotScoredException(ApiIdentity api, Exception reason)
    : Exception($"The contract of {api.Name.Value} {api.Version.Value} could not be scored", reason);
