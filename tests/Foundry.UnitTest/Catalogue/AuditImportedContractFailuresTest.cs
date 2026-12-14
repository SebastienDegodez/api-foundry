using Foundry.Application.ContractAudits;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design;
using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Contract;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.ContractAudits;

namespace Foundry.UnitTest.Catalogue;

/// <summary>
/// The audit of an imported contract at the pass of the catalogue (EP-001-S03), on the failures no scenario reaches: each
/// answers « failed » with the code of its reason and is never thrown, so that the pass goes on with the other APIs.
/// </summary>
public sealed class AuditImportedContractFailuresTest
{
    private static readonly ApiIdentity AcmePayments = ApiIdentity.Of("acme-payments", "2.3.0");
    private static readonly ApiOwner PaymentsTeam = ApiOwner.Of([new TeamSpaceId("payments-team")]);

    [Theory]
    [InlineData(Failure.NoContract, ContractNoLongerFoundException.Reason)]
    [InlineData(Failure.MicrocksSilent, MicrocksUnavailableException.Reason)]
    [InlineData(Failure.NotOpenApi, ContractNotSupportedException.Reason)]
    [InlineData(Failure.RulesNotReadable, AuditRulesNotReadableException.Reason)]
    [InlineData(Failure.RulesInvalid, AuditRulesInvalidException.Reason)]
    public async Task An_audit_that_cannot_be_made_answers_failed_with_the_code_of_its_reason(Failure failure, string reason)
    {
        var answer = await Audits(failure).AuditAsync(new AuditImportedContractQuery(AcmePayments, PaymentsTeam, null), TestContext.Current.CancellationToken);

        Assert.Equal((ImportedContractAuditOutcome.Failed, reason), (answer.Outcome, answer.FailureReason));
    }

    // A change of the ruleset alone, without a change of the contract, audits nothing again (light design, AuditImportedContract):
    // rules of the team that cannot be read or are invalid never turn the summary of a contract already audited into a failure.
    [Theory]
    [InlineData(Failure.RulesNotReadable)]
    [InlineData(Failure.RulesInvalid)]
    public async Task A_contract_of_the_print_last_audited_is_unchanged_whatever_the_rules_of_its_team(Failure failure)
    {
        var answer = await Audits(failure).AuditAsync(
            new AuditImportedContractQuery(AcmePayments, PaymentsTeam, ContractPrint.Of(FailingSources.Contract).Digest), TestContext.Current.CancellationToken);

        Assert.Equal((ImportedContractAuditOutcome.Unchanged, null), (answer.Outcome, answer.FailureReason));
    }

    private static ImportedContractAudits Audits(Failure failure)
    {
        var sources = new FailingSources(failure);
        return new ImportedContractAudits(
            new DesignImportedContractTexts(new ImportedContractTextsOfDesign(sources)), new YamlContractOutlines(),
                new TeamAuditRuleChoices(new TeamSpaceAuditRules(sources)));
    }

    /// <summary>What goes wrong when the pass audits the contract of acme-payments.</summary>
    public enum Failure
    {
        NoContract,
        MicrocksSilent,
        NotOpenApi,
        RulesNotReadable,
        RulesInvalid,
    }

    /// <summary>Microcks and the audit rules of payments-team, one of them failing as asked; a readable contract otherwise.</summary>
    private sealed class FailingSources(Failure failure) : IMicrocksContractsGateway, ITeamAuditRulesGateway
    {
        public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
            ValueTask.FromResult<ContractDocument?>(ContractOf(api));

        public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

        /// <summary>The readable contract of acme-payments Microcks holds.</summary>
        public const string Contract = """
            openapi: 3.0.3
            info:
              title: acme-payments
              version: "2.3.0"
            paths: {}
            """;

        /// <summary>Its REST APIs: the double serves no Events nor GraphQL API.</summary>

        public static IReadOnlyList<ImportedApi> ImportedApis() => [];

        public ContractDocument? ContractOf(ApiIdentity api) => failure switch
        {
            Failure.NoContract => null,
            Failure.MicrocksSilent => throw new MicrocksUnavailableException(),
            Failure.NotOpenApi => throw new ContractNotSupportedException("acme-payments.proto"),
            _ => new ContractDocument("acme-payments.yaml", Contract),
        };

        public ValueTask<AuditRuleChoices?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(Read(teamSpaceId));

        public AuditRuleChoices? Read(TeamSpaceId teamSpaceId) => failure switch
        {
            Failure.RulesNotReadable => throw new AuditRulesNotReadableException(),
            Failure.RulesInvalid => new AuditRuleChoices(1, [], new Dictionary<string, string> { ["audit.nameing"] = "error" }),
            _ => null,
        };
    }
}
