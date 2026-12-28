# AI provider administration

The instance administrator enables AI providers, GitHub Copilot CLI and an OpenAI-compatible endpoint, each for every team space or for named ones; a team space chooses one of those enabled for it, or none; every AI call is journaled with its input, skill, score and model version, read by the administrator and kept apart per team space (E4.5, §11 Audit, §11 Isolation).

Contexts: [Test design](../design.md) (the `IAiEngineGateway` gateway and its adapters, the journal), [Team context](../teamcontext.md) (unchanged: `RetrieveAiChoice` still reads the key `ai` of `config.yaml`), entry point (the Administration screen and its access). Tactical design: [design.md](../../../architecture/design.md) § Gateways (`IAiEngineGateway`, `IAiUsageJournalGateway`) and § Domain services (`AiScore`), shared kernel `EnabledSpaces` ([context-map.md](../../../architecture/context-map.md)). Builds on [AI gap filling](../ai-gap-filling/README.md). PRD: E4.5, §11 Audit, §11 Isolation, §19 (Administration : fournisseurs IA).

```mermaid
timeline
  title AI provider administration
  section Command
    ListAiProviders : Query, raises no event
    ListAiEngines : Query, raises no event
    GenerateExamples : asks only a provider enabled for the team space, journals the call
    ListAiUsage : Query, raises no event
  section Event
    AiCalled : one AI call of a team space, journaled
  section Read Model
    AiProviders : the providers the instance enables, their connection and the spaces each serves
    AiEngines : the engines enabled for this team space and the one it uses
    AiUsage : calls per provider over 30 days and the latest calls of every space
```

## Enable AI providers for some team spaces

Context: Test design, for the Administration screen (zones 1 and 2). Trigger: the administrator opens the Administration screen, which asks `GET /api/admin/ai-providers`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListAiProviders` | none |
| Outcome | Read Model | `AiProviders` | `Engines: list of (Provider: AiProvider, Model: text, Spaces: EnabledSpaces, Endpoint: text, Credential: text)` |

Rules:

- **Configured in administration only.** A provider is enabled by the instance's settings, never by a team space: Copilot CLI by its executable and model (`foundry.ai.copilot-cli.*`), the OpenAI-compatible endpoint by its base URL, model and key file (`foundry.ai.openai.url`, `.model`, `.key-path`). Each names the team spaces it serves (`foundry.ai.copilot-cli.spaces`, `foundry.ai.openai.spaces`): `*` for every team space, or a comma-separated list of team spaces; Copilot CLI serves every team space unless told otherwise, the OpenAI-compatible endpoint none until the administrator names its spaces or writes `*` (deny by default). A team's `config.yaml` names a provider, never an endpoint, a model or a key: a team space cannot add a provider (E4.5).
- **`EnabledSpaces`** is `*` or a set of `TeamSpaceId`; it admits a team space when it is `*` or lists it. An entry that is not a team space stops the start, naming its setting.
- `Endpoint` is the executable of Copilot CLI or the base URL of the endpoint; `Credential` says where its secret comes from (`COPILOT_GITHUB_TOKEN`, or the key file), never its value.
- Only an administrator reads it: an [administrator of the instance](../space-roles/README.md#who-administers-the-instance). Any other caller is refused `NotAnAdministrator` (403). The administrators' group is never read as a team space.

Observed: `AiProviders.Engines` (`copilot-cli`, every space; `openai`, `payments-team`).

## Offer a team space only the engines enabled for it

Context: Test design, for the Context screen (zone 6). Same trigger and fields as [Show which AI the team space uses](../ai-gap-filling/README.md#show-which-ai-the-team-space-uses).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListAiEngines` | `TeamSpaceId: TeamSpaceId` |
| Outcome | Read Model | `AiEngines` | `Engines: list of (Provider: AiProvider, Model: text)`, `Chosen: AiProvider?` |

Rules: `Engines` are only those whose `EnabledSpaces` admit the team space (§11 Isolation); `Chosen` is the team's `AiChoice` when it is one of them, none otherwise. A provider enabled for another team space never appears.

Observed: `AiEngines.Engines` (claims-team: `copilot-cli` only; payments-team: `copilot-cli` and `openai`), `AiEngines.Chosen`.

## Fill a gap only with a provider enabled for the team space

Context: Test design. Same trigger and fields as [Fill a gap with the AI the team space allows](../ai-gap-filling/README.md#fill-a-gap-with-the-ai-the-team-space-allows).

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GenerateExamples` | `ProposalId: identifier`, `TeamSpaceId: TeamSpaceId`, `Contract: ContractDocument` |
| State change | Domain Event | `AiCalled` | `Provider: AiProvider`, `Model: text`, `Skill: text`, `Input: text`, `Score: AiScore`; kept as an `AiCallEntry` with its `TeamSpaceId: TeamSpaceId` and `At: date and time` |
| State change | Domain Event | `ProposalSubmitted` | `ProposalId: ProposalId`, `TeamSpaceId: TeamSpaceId` |

Rules:

- **Only an enabled provider.** The team's `AiChoice` is used only when an engine of that provider is enabled for its team space; otherwise the generation is the one without AI: no gap is looked for and no engine is asked (E4.5). A team naming a provider not enabled for it gets no AI.
- **Every call is journaled** (§11 Audit), once the engine is asked, whether it answered or not, in the team space's own journal (§11 Isolation):
  - `Input`: what was sent, one line per gap, `<operation> <path> (<field name>)`, at most 20 lines then `… and <n> more`, at most 2,000 characters; never a value, so no masked value nor secret (the schema sent with it is not repeated);
  - `Skill`: what the engine was asked to do: `gap-filling`, Foundry's own instructions, when no skill was sent; since [team skills and agents](../team-skills/README.md), the skills sent with their commit (E4.1);
  - `Score`: `AiScore`, the share of the gaps asked whose answer the field's schema accepted, two decimals (`0.64` for 16 of 25), `0.00` when nothing was answered;
  - `Model`: the model version the provider names in its answer, else the configured model;
  - `At`: when the journal kept it.
- An engine's failure stays no refusal: it is a call journaled with a score of `0.00`.

Observed: `AiCalled` (payments-team, `openai`, `gpt-4o-mini`, `gap-filling`, `POST /pastry request.body.price (price)`, score), read through `AiUsage`.

## Show AI usage to the administrator

Context: Test design, for the Administration screen (zone 4). Trigger: the administrator opens the Administration screen, which asks `GET /api/admin/ai-usage`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListAiUsage` | `Since: date and time` |
| Outcome | Read Model | `AiUsage` | `Providers: list of (Provider: AiProvider, Calls: count)`, `Latest: list of (TeamSpaceId: TeamSpaceId, At: date and time, Provider: AiProvider, Model: text, Skill: text, Input: text, Score: AiScore)`, `Unreadable: list of TeamSpaceId` (journals not read whole, none of their calls counted), `Listed: yes or no` (no when the journals could not be listed: nothing is counted) |

Rules: `Since` is thirty days before the request. `Providers` counts the calls of every team space since then, by provider; `Latest` lists the 50 most recent calls since then, newest first, each with its team space. Each team space's journal is read apart, at most its 1,000 latest calls; only an administrator reads it (`NotAnAdministrator` otherwise).

Observed: `AiUsage.Providers` (`openai`: 1), `AiUsage.Latest` (input, skill, score, model of the payments-team call).

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Enable AI providers for some team spaces | #57 AC-01 (E4.5) |
| Offer a team space only the engines enabled for it | #57 AC-01, AC-02 (E4.5, §11 Isolation) |
| Fill a gap only with a provider enabled for the team space | #57 AC-02, AC-03 (E4.5, §11 Audit) |
| Show AI usage to the administrator | #57 AC-03 (§11 Audit, §11 Isolation) |
