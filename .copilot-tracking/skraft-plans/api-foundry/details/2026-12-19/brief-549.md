<!-- markdownlint-disable-file -->
# Light design: give the agent the context of its own team, never another's (#549)

## Context

- Team context (`TeamContext`, Application `TeamSpace`): reads the `.foundry/` folder of the team space the agent was consented for: its dictionaries (`ITeamFolderGateway`), its memory files (`ITeamFolderGateway`), its rules (`.foundry/rules/audit.yaml`, `ITeamAuditRulesGateway`, PRD §10 « règles d'audit et niveaux ») and its skills (`ITeamSkillFilesGateway`). Nothing is written.
- Catalogue, entry point only: the page « Pour les agents » (`GET /api/portal/agents`) shows the team context an agent connected from the space the person works in reads, and lists the new tool.
- API Foundry MCP (deployment, no code): one more CustomTools artifact, `get_team_context`, on one more operation of the plan.

## Use cases

- `ReadTeamContext` (Query, new, `Foundry.Application.TeamSpace`): input the space the person consented the agent for (`TeamSpaceId`, or none), the team spaces the person belongs to now (`TeamSpaceId`s, never the administrators' group) and the team the agent asks (text, or none: the consented one). Domain: `AgentConsent` (new, value object of `Foundry.Domain.TeamContext`): the readable team contexts (the consented space while the person still belongs to it, else none) and the one an asked name opens (the readable one, else none: another team, an unknown one or a name that is no team space answer alike). Reads `ITeamFolderGateway` (dictionaries, memory files), `ITeamAuditRulesGateway` (rules), `ITeamSkillFilesGateway` (skills, through `TeamSkills`). Read Model `TeamContextView` (new): `readable`, `context` (null when absent): `team`, `dictionaries` (name, field, values, whether the field names a credential: flagged, never refused), `memory` (same shape), `rules` (version, sets, levels), `skills` (name, kind, from, description, instructions).
- Entry point `GET /api/portal/agents/team-context?team=` (new): the consented space is the claim `foundry_space` of the caller's token, the team spaces those of its `groups` claim (`CallerTeamSpace.TeamsOf`). Exposed by API Foundry MCP as `get_team_context`.
- Entry point `GET /api/portal/agents` (changed): `teamContext` (the team space the caller works in: the `Foundry-Team-Space` header or their only space; none otherwise) replaces `teamSpaces`; `get_team_context` joins `tools`.

## Scenario groups

1. AC-01: `ReadTeamContext` for the consented space (walking skeleton through API Foundry MCP).
2. AC-02: `ReadTeamContext`, the readable contexts.
3. AC-04: `ReadTeamContext` asked for another team and for an unknown one.
4. AC-05: every answer of `ReadTeamContext`; then every tool, Markdown and page (integration).
5. AC-03: the page « Pour les agents » (API test, Vitest, Playwright).

## Assumptions

- Q1, Q2 validated: one tool `get_team_context`, one call; MCP only (the portal's own session carries no `foundry_space`: it reads no team context).
- Q3 validated, not applicable yet: no entry of the team context is produced by AI today (the files of `.foundry/` are written by people and changed by pull request; the memory is learned from corrections a person made). The flag « proposée par l'IA » joins the answer with the first AI-produced entry.
- The consented space travels in the claim `foundry_space` of the token the Foundry API receives (the person's token obtained by the elicitation of API Foundry MCP), until Foundry's own authorization server records the consent; the test realm writes it with a mapper of the elicitation client. Bounded at each call by the person's current team spaces.
- « Règles » are the audit rules and levels of `.foundry/rules/audit.yaml` (PRD §10): the only rules the team folder holds.
- The page shows the team context of the space the person works in, as every portal call resolves it; with several spaces and none chosen, it shows none.
