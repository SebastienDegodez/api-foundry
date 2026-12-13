using System.Collections.Concurrent;
using System.Text.Json.Serialization;

namespace Underwriting;

// A simplified, deterministic copy of the Multirisk Pro orchestrator of arazzo-insurance-demo: no Microcks, no LLM. Each
// read of a case moves it one stage on, as the advisor's page polls it, so the same navigation always gives the same
// calls. The five demo companies keep their outcome.
public sealed record Company(string Name, string Decision, double Surcharge, string Source, string Level, string[] Reasons, bool Client = true);

public static class Companies
{
    public static readonly IReadOnlyDictionary<string, Company> BySiren = new Dictionary<string, Company>
    {
        ["100000001"] = new("Boulangerie Les Délices du Port", "ACCEPT_WITH_SURCHARGE", 15, "LLM", "STANDARD", ["CLIMATE_HIGH"]),
        ["100000002"] = new("Atelier Mécanique Durand", "ACCEPT", 0, "LLM", "STANDARD", []),
        ["100000003"] = new("Transports Express Nord", "REFUSE", 0, "RULE", "STANDARD", ["COLLECTIVE_PROCEDURE"]),
        ["100000004"] = new("Restaurant Le Vieux Moulin", "REVIEW", 0, "LLM", "REINFORCED", ["FINANCIAL_FRAGILE", "OPEN_LITIGATION", "DATA_INCONSISTENT"]),
    };

    public static Company Of(string siren) =>
        BySiren.TryGetValue(siren, out var company) ? company : new("", "NOT_ELIGIBLE", 0, "RULE", "REINFORCED", ["UNKNOWN_CUSTOMER"], Client: false);
}

public enum Stage { Collecting, DataReview, Analysing, Decision, Decided }

public sealed class UnderwritingCase(string id, string siren, DateTimeOffset createdAt)
{
    public string Id { get; } = id;
    public string Siren { get; } = siren;
    public Company Company { get; } = Companies.Of(siren);
    public DateTimeOffset CreatedAt { get; } = createdAt;
    public Stage Stage { get; set; } = Stage.Collecting;
    public DataReview? DataReview { get; set; }
    public AdvisorDecision? Decision { get; set; }

    // A read moves the case on: the collection ends (to the data review, or straight to the decision for a company that
    // is no customer), the analyses end (to the decision).
    public void Advance() => Stage = Stage switch
    {
        Stage.Collecting => Company.Client ? Stage.DataReview : Stage.Decision,
        Stage.Analysing => Stage.Decision,
        _ => Stage,
    };
}

public sealed class Cases
{
    private readonly ConcurrentDictionary<string, UnderwritingCase> cases = new();
    private int next = 1000;

    public UnderwritingCase Open(string siren, DateTimeOffset now)
    {
        var id = $"UW-{Interlocked.Increment(ref next)}";
        return cases[id] = new UnderwritingCase(id, siren, now);
    }

    public UnderwritingCase? Find(string id) => cases.GetValueOrDefault(id);
}

public sealed record CaseRequest(string? Siren, string? Product);
public sealed record DataReviewRequest(bool Confirmed, Corrections? Corrections, string? Comment);
public sealed record Corrections(int? DeclaredHeadcount);
public sealed record AdvisorDecisionRequest(string? FinalDecision, double? SurchargePercent, string? Comment, string[]? AcknowledgedReasons);

public sealed record DataReview(bool Confirmed, Corrections Corrections, string Comment, DateTimeOffset ReviewedAt);
public sealed record AdvisorDecision(string FinalDecision, double SurchargePercent, bool FollowsRecommendation, string Comment, string[]? AcknowledgedReasons, DateTimeOffset DecidedAt);
public sealed record Recommendation(string Decision, double SurchargePercent, double Confidence, string[] Rationale, string Source);
public sealed record RiskReason(string Code, string Label, string StepId);
public sealed record Escalation(string Level, RiskReason[] Reasons);
public sealed record Step(string Label, int Phase, string Mode, string Kind, string Status, string[] DependsOn, object[] Calls);
public sealed record Error(string Code, string Message);

public sealed record CaseView(
    string CaseId, string Siren, string Product, string? CompanyName, DateTimeOffset CreatedAt, string Status,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.Never)] string? PendingAction,
    string[] StepOrder, IReadOnlyDictionary<string, Step> Steps, Recommendation? Recommendation, DataReview? DataReview,
    Escalation? Escalation, AdvisorDecision? AdvisorDecision);
