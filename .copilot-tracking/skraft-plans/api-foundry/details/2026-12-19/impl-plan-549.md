<!-- markdownlint-disable-file -->
# Implementation plan: the agent reads the context of its own team (#549)

| Group | Scenarios | Rule | Enters through | Production code it needs | Test-plan rows |
|---|---|---|---|---|---|
| 1 | S1 | the context of the consented space, in one call | `ReadTeamContext`, `GET /api/portal/agents/team-context`, `get_team_context` | Domain `AgentConsent`, `TeamDictionary.NamesCredential`; Application `ReadTeamContextUseCase` | Walking skeleton of S1, S1, credentials flag |
| 2 | S2–S4 | only the consented space, while the person belongs to it; any other answers as absent | `ReadTeamContext` | Domain `AgentConsent` | S2, S3, S4, AgentConsent |
| 3 | S5 | the page shows the team context of the space the person works in | `GET /api/portal/agents` | Api `AgentConnectionEndpoints`; webui `agents.ts`, messages | S5 |

The entry point reads the claims `foundry_space` and `groups`; the use case reads the existing Team context ports only.
