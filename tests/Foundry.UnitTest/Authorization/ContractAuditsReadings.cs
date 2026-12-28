using Foundry.Application.ContractAudits;

namespace Foundry.UnitTest.Authorization;

/// <summary>The readings of Contract governance, by the name the feature gives them.</summary>
internal static class ContractAuditsReadings
{
    public static IReadOnlyDictionary<string, Reading> ByName { get; } = new Dictionary<string, Reading>(StringComparer.Ordinal)
    {
        ["les audits"] = (ports, space, user, token) =>
            new ListContractAuditsUseCase(ports.Of<IOwnedAuditSources>(), user)
                .ListAsync(space, token),
        ["le détail d'un audit"] = (ports, space, user, token) =>
            new RetrieveContractAuditUseCase(ports.Of<IOwnedAuditSources>(), user)
                .RetrieveAsync(space, "git:api/acme-payments.yaml", token),
        ["les règles d'audit"] = (ports, space, user, token) =>
            new ListAuditRulesUseCase(ports.Of<IAuditRuleChoices>(), user)
                .ListAsync(space, token),
        ["les sources des contrats"] = (ports, space, user, token) =>
            new ListContractSourcesUseCase(ports.Of<ITeamContracts>(), ports.Of<IContractOutlines>(), ports.Of<IPrimarySources>(), ports.Of<IContractShapes>(), user)
                .ListAsync(space, token),
    };
}
