using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>Command: a person gives a connected agent of theirs a right to administer (A6.8), in place of the one it has.</summary>
public sealed record GiveAgentAdministrationCommand(RoleDecisionId Id, AgentReference Agent, AdministrationGiven Administration);
