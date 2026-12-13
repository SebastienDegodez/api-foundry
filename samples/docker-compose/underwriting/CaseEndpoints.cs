using System.Text.RegularExpressions;

namespace Underwriting;

// The four operations of contracts/underwriting-cases-1.0.0.yaml, with the refusals of the original orchestrator: an
// invalid SIREN, a case unknown, an action out of turn, a decision that departs from the suggestion without a comment, a
// reinforced decision that does not acknowledge every reason.
public static partial class CaseEndpoints
{
    [GeneratedRegex("^[0-9]{9}$")]
    private static partial Regex Siren();

    public static void MapCaseEndpoints(this WebApplication app)
    {
        app.MapPost("/underwriting-cases", (CaseRequest request, Cases cases, TimeProvider clock) =>
            request.Siren is { } siren && Siren().IsMatch(siren) && request.Product == "MULTIRISQUE_PRO"
                ? Results.Json(new { caseId = cases.Open(siren, clock.GetUtcNow()).Id, status = "IN_PROGRESS" }, statusCode: 202)
                : Results.Json(new Error("INVALID_SIREN", "A SIREN has nine digits; the product is MULTIRISQUE_PRO."), statusCode: 400));

        app.MapGet("/underwriting-cases/{caseId}", (string caseId, Cases cases) =>
        {
            if (cases.Find(caseId) is not { } @case)
            {
                return NotFound(caseId);
            }
            var view = CaseViews.Of(@case);
            @case.Advance();
            return Results.Json(view);
        });

        app.MapPost("/underwriting-cases/{caseId}/data-review", (string caseId, DataReviewRequest request, Cases cases, TimeProvider clock) =>
        {
            if (cases.Find(caseId) is not { } @case)
            {
                return NotFound(caseId);
            }
            if (@case.Stage != Stage.DataReview)
            {
                return Results.Json(new Error("NOT_EXPECTED", "The case is not waiting for the data review."), statusCode: 409);
            }
            @case.DataReview = new DataReview(request.Confirmed, request.Corrections ?? new Corrections(null), request.Comment ?? "", clock.GetUtcNow());
            @case.Stage = Stage.Analysing;
            return Results.Json(CaseViews.Of(@case));
        });

        app.MapPost("/underwriting-cases/{caseId}/advisor-decision", (string caseId, AdvisorDecisionRequest request, Cases cases, TimeProvider clock) =>
        {
            if (cases.Find(caseId) is not { } @case)
            {
                return NotFound(caseId);
            }
            if (@case.Stage != Stage.Decision)
            {
                return Results.Json(new Error("NOT_EXPECTED", "The case is not waiting for the decision."), statusCode: 409);
            }
            if (request.FinalDecision is not { } decision)
            {
                return Results.Json(new Error("INVALID_DECISION", "finalDecision is required."), statusCode: 400);
            }
            var suggestion = CaseViews.RecommendationOf(@case.Company);
            var surcharge = request.SurchargePercent ?? (decision == suggestion.Decision ? suggestion.SurchargePercent : 0);
            var follows = decision == suggestion.Decision && surcharge.Equals(suggestion.SurchargePercent);
            var comment = request.Comment ?? "";
            var reinforced = @case.Company.Level == "REINFORCED";
            if (reinforced && !@case.Company.Reasons.All(reason => request.AcknowledgedReasons?.Contains(reason) == true))
            {
                return Results.Json(new Error("REASONS_NOT_ACKNOWLEDGED", "A reinforced decision acknowledges every reason."), statusCode: 400);
            }
            if ((!follows || reinforced) && comment.Length == 0)
            {
                return Results.Json(new Error("COMMENT_REQUIRED", "A comment is required to depart from the suggestion or on a reinforced decision."), statusCode: 400);
            }
            @case.Decision = new AdvisorDecision(decision, surcharge, follows, comment, request.AcknowledgedReasons, clock.GetUtcNow());
            @case.Stage = Stage.Decided;
            return Results.Json(CaseViews.Of(@case));
        });
    }

    private static IResult NotFound(string caseId) =>
        Results.Json(new Error("NOT_FOUND", $"No case {caseId}."), statusCode: 404);
}
