using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.DeliveryPreview;

/// <summary>
/// Double of the gateway <see cref="IDeliveryChecks"/> for the acceptance tests: the format checks (OpenAPI, APIExamples
/// schema, operation keys, Arazzo) answer what the scenario scripts, passed otherwise; the domain then adds its own checks
/// on the files' text.
/// </summary>
internal sealed class ScriptedDeliveryChecks : IAsyncDeliveryChecks
{
    private static readonly DeliveryCheck[] FormatChecks =
        [DeliveryCheck.OpenapiValid, DeliveryCheck.ApiExamplesValid, DeliveryCheck.OperationKeysConform, DeliveryCheck.BodiesConform, DeliveryCheck.ArazzoValid];

    private readonly Dictionary<DeliveryCheck, List<CheckFinding>> scripted = [];

    /// <summary>A format check finds this in the candidate's files.</summary>
    public void Finds(DeliveryCheck check, CheckFinding finding)
    {
        if (!scripted.TryGetValue(check, out var findings))
        {
            findings = scripted[check] = [];
        }

        findings.Add(finding);
    }

    public CheckReport Check(DeliveryCandidate candidate) =>
        candidate.Report([.. FormatChecks.Select(check => new CheckResult(check, [.. scripted.GetValueOrDefault(check) ?? []]))]);
}
