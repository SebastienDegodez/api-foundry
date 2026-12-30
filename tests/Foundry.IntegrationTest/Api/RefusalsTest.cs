using Foundry.Application.Design.Published;
using Foundry.Api.Shared;
using Foundry.Application.ClientGeneration;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Application.ContractAudits;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.ClientGeneration;
using Foundry.Domain.Contract;
using Foundry.Domain.Proposal;
using Foundry.Application.Traffic;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Domain.Traffic;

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
    public void A_client_written_outside_its_folder_names_the_folder_then_each_file()
    {
        var refusal = new ClientWrittenOutsideItsFolderException(new RepositoryPath("src/AcmePayments.Client/Generated"),
            [new RepositoryPath("README.md"), new RepositoryPath("src/Other.cs")]);

        Assert.Equal(
            (422, "ClientWrittenOutsideItsFolder",
                "files outside src/AcmePayments.Client/Generated/ changed while Kiota wrote the client: README.md, src/Other.cs; the client is refused and nothing was written",
                "src/AcmePayments.Client/Generated|README.md|src/Other.cs"),
            Flat(Refusals.Of(refusal, Language.English)));
    }

    [Fact]
    public void A_folder_of_the_client_that_is_a_link_is_named()
    {
        var answer = Refusals.Of(new ClientFolderLinkedException("src"), Language.French);

        Assert.Equal((422, "ClientFolderLinked", "src est un lien : Kiota écrirait le client là où il mène ; rien n'a été écrit", "src"), Flat(answer));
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
    public void The_refusals_a_context_translates_from_another_answer_as_the_refusals_they_stand_in_for()
    {
        Assert.Equal(
            Flat(Refusals.Of(new AuditRulesNotReadableException(), Language.English)),
            Flat(Refusals.Of(new AuditRulesUnreadableException(), Language.English)));
        Assert.Equal(
            Flat(Refusals.Of(new MicrocksUnavailableException(), Language.English)),
            Flat(Refusals.Of(new ImportedContractsUnavailableException(), Language.English)));
        Assert.Equal(
            Flat(Refusals.Of(new ContractNotSupportedException("orders.yaml"), Language.French)),
            Flat(Refusals.Of(new ImportedContractNotSupportedException(), Language.French)));
        Assert.Equal(
            Flat(Refusals.Of(new DictionaryNotReadableException(new DictionaryName("customers.csv")), Language.English)),
            Flat(Refusals.Of(new TeamDictionaryNotReadableException("customers.csv", new InvalidOperationException()), Language.English)));
    }

    [Fact]
    public void Each_translated_refusal_answers_the_status_and_the_reason_of_its_counterpart()
    {
        Assert.Equal(
            [(422, "AuditRulesNotReadable"), (503, "MicrocksUnavailable"), (422, "ContractNotSupported"), (422, "DictionaryNotReadable")],
            new Exception[]
                {
                    new AuditRulesUnreadableException(),
                    new ImportedContractsUnavailableException(),
                    new ImportedContractNotSupportedException(),
                    new TeamDictionaryNotReadableException("customers.csv", new InvalidOperationException()),
                }
                .Select(refusal => Refusals.Of(refusal, Language.English))
                .Select(answer => (answer!.Status, answer.Refusal.Reason)));
    }

    [Fact]
    public void A_request_the_entry_point_cannot_read_names_each_field_it_lacks_one_parameter_each()
    {
        Assert.Equal(
            (400, "MalformedRequest", "the request gives no valid value for apiName, apiVersion", "apiName|apiVersion"),
            Flat(Refusals.Of(new MalformedRequestException("apiName", "apiVersion"), Language.English)));
        Assert.Equal(
            (400, "MalformedRequest", "la requête ne donne aucune valeur valide pour scope", "scope"),
            Flat(Refusals.Of(new MalformedRequestException("scope"), Language.French)));
    }

    [Fact]
    public void A_flow_bound_to_contracts_answers_409_with_the_flow_and_its_APIs()
    {
        ValueList<ApiIdentity> bound = [ApiIdentity.Of("Order API", "1.3"), ApiIdentity.Of("Billing API", "1.0")];
        Assert.Equal(
            (409, "TrafficFlowBound", "orders-service is bound to Order API 1.3, Billing API 1.0: Foundry compares each call with its contract", "orders-service|Order API 1.3, Billing API 1.0"),
            Flat(Refusals.Of(new ProposedFlowBoundException("orders-service", bound, new TrafficFlowBoundException("orders-service", bound)), Language.English)));
    }

    [Fact]
    public void A_har_file_past_one_of_its_bounds_answers_413_with_the_bound_it_breaks()
    {
        Assert.Equal(
            [(413, "HarTooManyEntries", "2000"), (413, "HarValueTooLong", "4194304"), (413, "HarTooManyTokens", "1000000")],
            new[] { (RecordingBound.Entries, 2000L), (RecordingBound.ValueCharacters, 4_194_304L), (RecordingBound.Tokens, 1_000_000L) }
                .Select(bound => Refusals.Of(new RecordingTooLargeException(bound.Item1, bound.Item2), Language.English))
                .Select(answer => (answer!.Status, answer.Refusal.Reason, string.Join("|", answer.Refusal.Parameters))));
    }

    [Fact]
    public void A_har_file_naming_a_field_twice_answers_400_with_the_field()
    {
        Assert.Equal(
            (400, "HarFieldRepeated", "the HAR file names the field request twice in one object, which no browser exports: export the session again from your browser", "request"),
            Flat(Refusals.Of(new RecordingFieldRepeatedException("request"), Language.English)));
    }

    [Fact]
    public void Each_source_that_did_not_answer_is_a_parameter_of_its_own()
    {
        var answer = Refusals.Of(new ContractSourcesUnreachableException(["microcks", "git"]), Language.English);

        Assert.Equal((503, "HarContractSourcesUnreachable", "microcks|git"), (answer!.Status, answer.Refusal.Reason, string.Join("|", answer.Refusal.Parameters)));
        Assert.Contains("(microcks, git did not answer)", answer.Refusal.Detail, StringComparison.Ordinal);
        Assert.Equal(30, answer.RetryAfterSeconds);
    }

    [Fact]
    public void Each_credential_a_har_file_carries_is_a_parameter_of_its_own_named_in_the_request_s_language()
    {
        var answer = Refusals.Of(new HarCarriesCredentialsException(["Authorization"], ["api_key"]), Language.English);

        Assert.Equal(["the header Authorization", "the query parameter api_key"], answer!.Refusal.Parameters);
        Assert.StartsWith("the HAR file carries a credential: mask the header Authorization, the query parameter api_key in your browser", answer.Refusal.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void Each_finding_of_an_unreadable_Arazzo_document_follows_its_name_as_a_parameter_of_its_own()
    {
        var answer = Refusals.Of(new ArazzoNotReadableException("orders.arazzo.yaml", ["no workflows", "no info"]), Language.English);

        Assert.Equal(
            (422, "ArazzoNotReadable", "orders.arazzo.yaml is not an Arazzo document Foundry can read: no workflows · no info", "orders.arazzo.yaml|no workflows|no info"),
            Flat(answer));
    }

    [Fact]
    public void An_exception_that_is_no_refusal_is_left_to_the_host()
    {
        Assert.Null(Refusals.Of(new InvalidOperationException("bug"), Language.English));
    }

    private static (int, string, string, string) Flat(RefusalAnswer? answer) =>
        answer is null ? default : (answer.Status, answer.Refusal.Reason, answer.Refusal.Detail, string.Join("|", answer.Refusal.Parameters));
}
