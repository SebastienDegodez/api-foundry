using Foundry.Domain.Proposal;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// Double of the gateway of the delivery checks for the acceptance tests: the format checks (OpenAPI, APIExamples schema,
/// operation keys, Arazzo) answer what the scenario scripts, passed otherwise; the domain then adds its own checks on the
/// files' text. The real format checks are proven by the infrastructure tests on the reference invalid files. Port of
/// ScriptedDeliveryChecks.java.
/// </summary>
internal sealed class ScriptedDeliveryChecks : IDeliveryChecks
{
    private static readonly DeliveryCheck[] FormatChecks = [DeliveryCheck.OpenapiValid, DeliveryCheck.ApiExamplesValid, DeliveryCheck.OperationKeysConform, DeliveryCheck.ArazzoValid];

    private readonly Dictionary<DeliveryCheck, List<CheckFinding>> scripted = [];

    /// <summary>A format check finds this in the candidate's files.</summary>
    internal void Finds(DeliveryCheck check, CheckFinding finding)
    {
        if (!scripted.TryGetValue(check, out var found))
        {
            found = [];
            scripted[check] = found;
        }

        found.Add(finding);
    }

    public CheckReport Check(DeliveryCandidate candidate) =>
        candidate.Report([.. FormatChecks.Select(check => new CheckResult(check, [.. scripted.GetValueOrDefault(check) ?? []]))]);
}
