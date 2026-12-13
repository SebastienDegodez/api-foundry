namespace Underwriting;

// The case as the contract writes it: its twelve steps, their status at its stage, the suggestion once the analyses end.
public static class CaseViews
{
    private sealed record StepDefinition(string Id, string Label, int Phase, string Mode, string Kind, string[] DependsOn);

    private static readonly StepDefinition[] Definitions =
    [
        new("checkAccount", "Compte client", 1, "CHAIN", "SERVICE", []),
        new("companyIdentity", "Identité légale", 2, "PARALLEL", "SERVICE", ["checkAccount"]),
        new("legalEvents", "Annonces légales", 2, "PARALLEL", "SERVICE", ["checkAccount"]),
        new("financials", "Bilans", 2, "PARALLEL", "SERVICE", ["checkAccount"]),
        new("openItems", "Sinistres et contrats", 2, "PARALLEL", "SERVICE", ["checkAccount"]),
        new("dataQuality", "Qualité des données", 3, "CHAIN", "LLM", ["companyIdentity", "legalEvents", "financials", "openItems"]),
        new("dataReview", "Validation des données", 3, "CHAIN", "HUMAN", ["dataQuality"]),
        new("climateRisk", "Risque climatique", 4, "PARALLEL", "LLM", ["dataReview"]),
        new("financialHealth", "Santé financière", 4, "PARALLEL", "LLM", ["dataReview"]),
        new("openItemsReview", "Encours", 4, "PARALLEL", "RULE", ["dataReview"]),
        new("synthesis", "Suggestion", 5, "CHAIN", "LLM", ["climateRisk", "financialHealth", "openItemsReview"]),
        new("advisorDecision", "Décision du conseiller", 6, "CHAIN", "HUMAN", ["synthesis"]),
    ];

    private static readonly IReadOnlyDictionary<string, string> ReasonLabels = new Dictionary<string, string>
    {
        ["UNKNOWN_CUSTOMER"] = "L'entreprise n'est pas cliente",
        ["COLLECTIVE_PROCEDURE"] = "Redressement judiciaire publié au BODACC",
        ["CLIMATE_HIGH"] = "Risque de submersion marine fort",
        ["FINANCIAL_FRAGILE"] = "Finances fragiles",
        ["OPEN_LITIGATION"] = "Un sinistre ouvert en contentieux",
        ["DATA_INCONSISTENT"] = "Effectif déclaré incohérent",
    };

    private static readonly IReadOnlyDictionary<string, string> ReasonSteps = new Dictionary<string, string>
    {
        ["UNKNOWN_CUSTOMER"] = "checkAccount",
        ["COLLECTIVE_PROCEDURE"] = "legalEvents",
        ["CLIMATE_HIGH"] = "climateRisk",
        ["FINANCIAL_FRAGILE"] = "financialHealth",
        ["OPEN_LITIGATION"] = "openItemsReview",
        ["DATA_INCONSISTENT"] = "dataQuality",
    };

    public static Recommendation RecommendationOf(Company company) =>
        new(company.Decision, company.Surcharge, company.Source == "RULE" ? 1 : 0.87,
            company.Reasons.Length == 0 ? ["Entreprise saine", "Risques faibles"] : company.Reasons.Select(code => ReasonLabels[code]).ToArray(),
            company.Source);

    public static Escalation EscalationOf(Company company) =>
        new(company.Level, company.Reasons.Select(code => new RiskReason(code, ReasonLabels[code], ReasonSteps[code])).ToArray());

    public static CaseView Of(UnderwritingCase @case)
    {
        var suggested = @case.Stage is Stage.Decision or Stage.Decided;
        return new CaseView(
            @case.Id, @case.Siren, "MULTIRISQUE_PRO", @case.Company.Client ? @case.Company.Name : null, @case.CreatedAt,
            @case.Stage switch
            {
                Stage.DataReview or Stage.Decision => "WAITING_ADVISOR",
                Stage.Decided => "DECIDED",
                _ => "IN_PROGRESS",
            },
            @case.Stage switch
            {
                Stage.DataReview => "DATA_REVIEW",
                Stage.Decision => "DECISION",
                _ => null,
            },
            Definitions.Select(step => step.Id).ToArray(),
            Definitions.ToDictionary(step => step.Id, step => new Step(step.Label, step.Phase, step.Mode, step.Kind, StatusOf(@case, step), step.DependsOn, [])),
            suggested ? RecommendationOf(@case.Company) : null,
            @case.DataReview,
            suggested ? EscalationOf(@case.Company) : null,
            @case.Decision);
    }

    // Where each step stands at the stage of the case. A company that is no customer skips everything after its account;
    // a rule decides alone (no LLM) once the BODACC shows a collective procedure.
    private static string StatusOf(UnderwritingCase @case, StepDefinition step)
    {
        var index = Array.FindIndex(Definitions, definition => definition.Id == step.Id);
        if (!@case.Company.Client && index > 0)
        {
            return step.Id == "advisorDecision" ? AdvisorStatus(@case) : "SKIPPED";
        }
        if (@case.Company.Source == "RULE" && step.Kind == "LLM" && index > 6)
        {
            return @case.Stage >= Stage.Decision ? "SKIPPED" : "PENDING";
        }
        return @case.Stage switch
        {
            Stage.Collecting => index == 0 ? "DONE" : index <= 4 ? "RUNNING" : "PENDING",
            Stage.DataReview => index <= 5 ? "DONE" : index == 6 ? "WAITING" : "PENDING",
            Stage.Analysing => index <= 6 ? "DONE" : index <= 9 ? "RUNNING" : "PENDING",
            Stage.Decision => index <= 10 ? "DONE" : "WAITING",
            _ => "DONE",
        };
    }

    private static string AdvisorStatus(UnderwritingCase @case) => @case.Stage switch
    {
        Stage.Decision => "WAITING",
        Stage.Decided => "DONE",
        _ => "PENDING",
    };
}
