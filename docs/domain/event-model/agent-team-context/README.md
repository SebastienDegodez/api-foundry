# Team context for an agent

An agent connected by a member of a team reads, through API Foundry MCP, the private context of the team space the person consented it for, and of no other: its dictionaries, its memory, its rules and its skills, in one call of the tool `get_team_context`. Another team's context, whatever the person's other team spaces or their administration of the platform, answers exactly as a team that does not exist. The context is served by API Foundry MCP only: the members of the team read it in their team space, and no Markdown nor page of the portal carries it to another team.

Contexts: Team context (read only), entry points, API Foundry MCP. PRD: FR-203 (the team context, readable only by an agent connected by a member), FR-205 (the rights of the team of the person who connected the agent), NFR-02 (never exposed outside the team, on any surface), NFR-04 (no secret).

```mermaid
timeline
  title Team context for an agent
  section Query
    ReadTeamContext : the context of the consented team space, in one answer
  section Read Model
    TeamContextView : the readable team contexts, and the context asked
```

## Read the team context

Context: API Foundry MCP, then Team context. Trigger: an agent connected by a person calls the tool `get_team_context` at the address of API Foundry MCP, with or without a `team`; the gateway calls `GET /api/portal/agents/team-context?team=` with the person's own token and the name of the agent. The entry point reads two facts: the team space the person [connected the agent](../agent-connection/README.md) for (for a program that calls Foundry itself, the claim `foundry_space` of its token; none when absent or not a team space name), and the team spaces the person belongs to now (claim `groups`, never the administrators' group).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Tool | `get_team_context` (CustomTools artifact of `deploy/mcp/configuration`) | `team: text`, optional |
| Trigger | Query | `ReadTeamContext` (new) | `Consented: TeamSpaceId?`, `MemberOf: TeamSpaceId[]`, `Asked: text?` |
| Decides | Value object | `AgentConsent` (new) | the readable team contexts: the consented space while the person belongs to it, else none; the one an asked name opens: the readable one, asked by its name or by none, else none |
| Reads | Port | `ITeamFolderGateway`, `ITeamAuditRulesGateway`, `ITeamSkillFilesGateway` (unchanged) | the dictionaries and memory files of `.foundry/`, `.foundry/rules/audit.yaml`, the skills and agents of the company and of the team space |
| Outcome | Read Model | `TeamContextView` | `readable` (`["checkout-team"]`); `asked`, left out when the name opens none: `team`, `dictionaries` and `memory` (`name`, `field`, `items`, `credentials`), `rules` (`version`, `sets`, `levels` as `rule` and `level`; left out without `audit.yaml`), `skills` (`name`, `kind`, `from`, `description`, `instructions`) |

Rules:

- **One call.** Everything the agent needs of its team comes in one answer, the list of what it may read with it.
- **The consented space alone.** An agent is connected for one space; the person's other team spaces and the administration of the platform open nothing. The consent is bounded at each call by the person's current team spaces: a space they left opens nothing.
- **Absent alike.** Another team, a team that does not exist and a name that is no team space all answer `{"readable": [...]}`, byte for byte.
- **Signalé, valeurs masquées (NFR-04).** A dictionary or a memory file whose field names a credential (`password`, `userPwd`…) is served with its `name`, its `field` and `credentials: true`, its `items` left empty: its values never reach the agent; a skill that gives a credential a value is refused when the team folder is read, as for a generation.
- **Provenance.** No entry is produced by AI today: the files of `.foundry/` are written by people and changed by pull request, and the memory is learned from corrections people made. An entry an AI proposes will be served flagged « proposée par l'IA » with its date, and « relue par » once reviewed.
- **MCP only.** The portal's own session is no agent: it reads no team context through this route.

Observed: the agent of Karim, member of checkout-team and loyalty and administrator, connected for checkout-team, calls `get_team_context` without `team`: `readable` `["checkout-team"]`, the dictionary `devises.yaml` (EUR, GBP, CHF), the rule « montants en centimes », the memory entry « le panier expire après 30 minutes » and the skill « écrire un test de paiement »; with `team` `payments-team`, then `equipe-fantome`, the same `{"readable":["checkout-team"]}`. No tool, Markdown or page answers Karim the rule « remboursement plafonné à 5 000 € » of payments-team.

## Show the team context of an agent

Context: Catalogue, entry point only, [Show how to connect an agent](../agent-context/README.md#show-how-to-connect-an-agent). The accesses of « Connecter un agent » show « Contexte d'équipe : checkout-team », the team space the person works in (the `Foundry-Team-Space` header, or their only team space; none otherwise), and no other team space; `get_team_context` is listed with `search_apis`, both « lecture ».

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Read the team context | #549 AC-01, AC-02, AC-04, AC-05 |
| Show the team context of an agent | #549 AC-03 |
