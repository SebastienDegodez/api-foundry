namespace Foundry.Domain.Design;

/// <summary>
/// The extension a workflow's document writes to say what it is built from: <c>x-foundry-scenario</c> and a scenario's
/// reference, or <c>x-foundry-correlation</c> and the header, or <c>trace_id</c>, that correlates a journey. Never a value
/// of the traffic (§11 Données).
/// </summary>
public sealed record WorkflowMark(string Name, string Value)
{
    internal const string Trace = "trace_id";

    /// <summary>The mark of a scenario's workflow.</summary>
    internal static WorkflowMark Scenario(ScenarioWorkflow workflow) =>
        new("x-foundry-scenario", workflow.Heading.Title.Reference.Text());

    /// <summary>The mark of a journey's workflow, built by this rule.</summary>
    public static WorkflowMark Journey(Journey journey, CorrelationRule rule) =>
        new("x-foundry-correlation", Correlation(journey, rule));

    /// <summary>The header that correlates the journey, or <c>trace_id</c>.</summary>
    public static string Correlation(Journey journey, CorrelationRule rule) =>
        journey.NeedsReview() ? Trace : rule.Header.Name;
}
