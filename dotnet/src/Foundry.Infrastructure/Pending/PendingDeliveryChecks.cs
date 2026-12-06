using Foundry.Domain.Proposal;

namespace Foundry.Infrastructure.Pending;

/// <summary>
/// Stands for the format checks of E1.10 (Java's <c>ParsedDeliveryChecks</c>: OpenAPI validity, APIExamples schema,
/// operation keys, Arazzo schema) until they are ported. Fails closed: the OpenAPI check fails on every candidate, so that
/// nothing leaves Foundry unchecked; the domain's own checks on the files' text (secrets, AI mention) still run.
/// </summary>
public sealed class PendingDeliveryChecks : IDeliveryChecks
{
    private const string NotPorted = "the format checks are not available on this host yet";

    public CheckReport Check(DeliveryCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        return candidate.Report(
        [
            new CheckResult(DeliveryCheck.OpenapiValid, [new CheckFinding(FindingReason.OpenApiInvalid, string.Empty, NotPorted)]),
            CheckResult.Passed(DeliveryCheck.ApiExamplesValid),
            CheckResult.Passed(DeliveryCheck.OperationKeysConform),
            CheckResult.Passed(DeliveryCheck.ArazzoValid),
        ]);
    }
}
