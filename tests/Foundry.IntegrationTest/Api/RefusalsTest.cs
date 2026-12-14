using Foundry.Api.Shared;
using Foundry.Application.Proposal;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Contract;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.TeamSpace;

namespace Foundry.IntegrationTest.Api;

/// <summary>
/// The refusals of the core as HTTP answers, one place for all: RFC 9457 problems with the status, its title, the detail
/// in the request's language, the reason and the parameters as text.
/// </summary>
public sealed class RefusalsTest
{
    [Fact]
    public void A_refusal_without_parameter_answers_its_status_and_its_message()
    {
        var answer = Refusals.Of(new ProposalNotFoundException(new ProposalId("p-1")), Language.English);

        Assert.Equal((404, "ProposalNotFound", "no such proposal", ""), Flat(answer));
    }

    [Fact]
    public void A_refusal_is_a_problem_titled_with_its_status_phrase()
    {
        var refusal = Refusals.Of(new ProposalNotFoundException(new ProposalId("p-1")), Language.French)!.Refusal;

        Assert.Equal(("Not Found", 404, "ProposalNotFound"), (refusal.Title, refusal.Status, refusal.Reason));
        Assert.NotEmpty(refusal.Detail);
    }

    [Fact]
    public void The_teams_of_another_team_s_API_are_joined_with_a_comma()
    {
        var answer = Refusals.Of(
            new ApiOwnedByAnotherTeamException(ApiIdentity.Of("Order API", "1.3"), ApiOwner.Of([new TeamSpaceId("orders-team"), new TeamSpaceId("claims-team")])),
            Language.English);

        Assert.Equal(
            (403, "ApiOwnedByAnotherTeam", "Order API 1.3 belongs to the team claims-team, orders-team: only its team changes it", "Order API 1.3|claims-team, orders-team"),
            Flat(answer));
    }

    [Fact]
    public void A_number_is_a_parameter_written_as_text()
    {
        var answer = Refusals.Of(new DictionaryLineEmptyException(new DictionaryName("pastries"), 3), Language.French);

        Assert.Equal((422, "DictionaryLineEmpty", "ligne vide en 3 dans le dictionnaire pastries", "pastries|3"), Flat(answer));
    }

    [Fact]
    public void A_retention_out_of_bounds_names_the_bound_it_breaks_without_parameter()
    {
        var answer = Refusals.Of(new RetentionDaysInvalidException("45", RetentionBound.Maximum), Language.English);

        Assert.Equal((422, "RetentionDaysInvalid", "retention of 45 days refused: at most 30 days", ""), Flat(answer));
    }

    [Fact]
    public void A_forge_refusal_names_the_forge_and_the_branch()
    {
        var answer = Refusals.Of(new PullRequestRefusedException(Forge.GitHub, new BranchName("foundry/p-1")), Language.English);

        Assert.Equal(409, answer?.Status);
        Assert.Equal(["GitHub", "foundry/p-1"], answer?.Refusal.Parameters);
    }

    [Fact]
    public void An_audit_outside_the_team_space_answers_404_with_the_contract()
    {
        var answer = Refusals.Of(new ContractAuditNotFoundException("microcks:Order API:1.3"), Language.English);

        Assert.Equal((404, "ContractAuditNotFound", "no audit of the contract microcks:Order API:1.3 in your team space", "microcks:Order API:1.3"), Flat(answer));
    }

    [Fact]
    public void A_secondary_source_names_its_primary_source()
    {
        var answer = Refusals.Of(new ContractIsSecondarySourceException("microcks:Order API:1.3", "git:openapi.yaml"), Language.English);

        Assert.Equal(
            (409, "ContractIsSecondarySource", "microcks:Order API:1.3 is a secondary source: Foundry compares it with its primary source git:openapi.yaml and never changes it", "microcks:Order API:1.3|git:openapi.yaml"),
            Flat(answer));
    }

    [Fact]
    public void The_refusals_of_a_correction_answer_409_with_the_contract()
    {
        Assert.Equal(
            (409, "ContractNotInRepository", "the contract microcks:Order API:1.3 was read in Microcks: Foundry opens a pull request only on your team's repository, its primary source", "microcks:Order API:1.3"),
            Flat(Refusals.Of(new ContractNotInRepositoryException("microcks:Order API:1.3"), Language.English)));
        Assert.Equal(
            (409, "ContractCorrectionEmpty", "no finding of git:openapi.yaml can be fixed automatically: there is no line to change", "git:openapi.yaml"),
            Flat(Refusals.Of(new ContractCorrectionEmptyException("git:openapi.yaml"), Language.English)));
        Assert.Equal(
            (409, "ContractCorrectionOutdated", "the fixed version of git:openapi.yaml changed since you previewed it: nothing is opened, preview it again", "git:openapi.yaml"),
            Flat(Refusals.Of(new ContractCorrectionOutdatedException("git:openapi.yaml"), Language.English)));
    }

    [Fact]
    public void An_invalid_audit_ruleset_answers_422_with_the_unknown_name()
    {
        Assert.Equal(
            (422, "AuditRulesInvalid", "unknown set, rule or level owasp in .foundry/rules/audit.yaml, or a rule of a set not turned on: the sets are security, the levels error, warning and disabled", "owasp"),
            Flat(Refusals.Of(new AuditRulesInvalidException("owasp"), Language.English)));
    }

    [Fact]
    public void An_unreadable_audit_ruleset_answers_422_without_parameter()
    {
        Assert.Equal(
            (422, "AuditRulesNotReadable", ".foundry/rules/audit.yaml not readable: version (a whole number from 1), sets (a list of names) and levels (rule: error, warning or disabled)", ""),
            Flat(Refusals.Of(new AuditRulesNotReadableException(), Language.English)));
    }

    [Fact]
    public void An_exception_that_is_no_refusal_is_left_to_the_host()
    {
        Assert.Null(Refusals.Of(new InvalidOperationException("bug"), Language.English));
    }

    private static (int, string, string, string) Flat(RefusalAnswer? answer) =>
        answer is null ? default : (answer.Status, answer.Refusal.Reason, answer.Refusal.Detail, string.Join("|", answer.Refusal.Parameters));
}
