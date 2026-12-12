using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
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

    [Theory]
    [InlineData(Failure.NoContract, ContractNoLongerFoundException.Reason)]
    [InlineData(Failure.MicrocksSilent, MicrocksUnavailableException.Reason)]
    [InlineData(Failure.NotOpenApi, ContractNotSupportedException.Reason)]
    [InlineData(Failure.RulesNotReadable, AuditRulesNotReadableException.Reason)]
    [InlineData(Failure.RulesInvalid, Domain.Contract.AuditRulesInvalidException.Reason)]
    public void An_audit_that_cannot_be_made_answers_failed_with_the_code_of_its_reason(Failure failure, string reason)
    {
        var sources = new FailingSources(failure);
        var audits = new AuditImportedContractUseCase(
            new RetrieveImportedContractTextUseCase(sources), new YamlContractOutlines(), new TeamRulesets(new RetrieveAuditRuleChoicesUseCase(sources)));

        var answer = audits.Handle(new AuditImportedContractQuery(AcmePayments, ApiOwner.Of([new TeamSpaceId("payments-team")]), null));

        Assert.Equal((ImportedContractAuditOutcome.Failed, reason), (answer.Outcome, answer.FailureReason));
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
        private const string Contract = """
            openapi: 3.0.3
            info:
              title: acme-payments
              version: "2.3.0"
            paths: {}
            """;

        public IReadOnlyList<ImportedApi> ImportedApis() => [];

        public ContractDocument? ContractOf(ApiIdentity api) => failure switch
        {
            Failure.NoContract => null,
            Failure.MicrocksSilent => throw new MicrocksUnavailableException(),
            Failure.NotOpenApi => throw new ContractNotSupportedException("acme-payments.proto"),
            _ => new ContractDocument("acme-payments.yaml", Contract),
        };

        public AuditRuleChoices? Read(TeamSpaceId teamSpaceId) => failure switch
        {
            Failure.RulesNotReadable => throw new AuditRulesNotReadableException(),
            Failure.RulesInvalid => new AuditRuleChoices(1, [], new Dictionary<string, string> { ["audit.nameing"] = "error" }),
            _ => null,
        };
    }
}
