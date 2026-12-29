# Connect an agent

An agent does nothing in API Foundry until its person has connected it. On « Connecter un agent », they read which agent asks, choose one team space, and tick what
it may do there: read, or read and propose. The agent does this and nothing else, within what its person may do at the time of each call. It never approves a proposal,
administers no token and does not change its own rights.

Context: [Access](../access.md). The front of API Foundry MCP tells Foundry which agent calls ([ADR-001](../../../adr/adr-001-api-foundry-mcp-on-reshapr.md)); the
security (`IUserAuthorization`) applies what was ticked for every context. PRD: A6.5, A6.8, A6.9.

```mermaid
sequenceDiagram
  participant Agent
  participant MCP as API Foundry MCP
  participant Foundry
  participant Person as Browser of the person
  participant Provider as Identity provider
  Agent->>MCP: calls a tool, with its own token
  MCP->>Foundry: which agent is it? (GET /api/agent-presence)
  Note over Foundry: this agent waits for its person
  MCP-->>Agent: your person must open this page
  Person->>Foundry: « Connecter un agent »: one space, what it may do
  Person->>Provider: signs in, as before
  Provider-->>MCP: the token of the person
  Agent->>MCP: calls again
  MCP->>Foundry: the token of the person, and the name of the agent
  Note over Foundry: serves what was ticked, and nothing else
```

```mermaid
timeline
  title Connect an agent
  section Command
    PresentAgent : an agent calls API Foundry MCP
    ConnectAgent : its person ticks what it may do
    RefuseAgent : its person refuses it
  section Query
    ListWaitingAgents : the person opens the page
    IdentifyAgent : a call names its agent
  section Read Model
    AgentConnections : the agents that wait, and what each connected one may do
```

## Present an agent

Trigger: the front of API Foundry MCP calls `GET /api/agent-presence` with the token of the agent, before each call of the gateway.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `PresentAgent` (new) | `Id: RoleDecisionId`, `Agent: PersonAgent`: the person (issuer, identifier) and the client the token was issued to |
| State change | Aggregate | `AgentConnections.Present`, `IAgentConnectionJournalGateway.RecordAsync` | one entry `asked`, unless the agent is connected or already waits |
| Outcome | Header | `X-Foundry-Agent` | a fingerprint of the person, and the client; absent when the token is not one of an agent |

Rules:

- **204 whoever calls.** Foundry refuses nobody here: the gateway refuses the token, and tells the agent where to sign in. Only a journal that cannot be read answers 503, and the front then lets no call through.
- **An agent waits one hour**, then asks again by calling again.
- **The client is what the provider writes** in `azp`, `client_id` or `appid`: no claim to configure. Two installations of one client are one agent.

## Connect or refuse an agent

Trigger: `POST /api/my-agents/connections`, body `{ "client": "claude-code", "space": "payments-team", "mayPropose": false }`, or `POST /api/my-agents/refusals`, body
`{ "client": "claude-code" }`. The page reads `GET /api/my-agents/waiting` first.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ConnectAgent`, `RefuseAgent` (new) | `Id`, `Client: AgentClient`; for a connection `Space: TeamSpaceId`, `MayPropose: bool` |
| Reads | Port | `IPersonSignedIn`, `IUserAuthorization` | the person signed in to the web page, their role in the space, whether they change something there |
| State change | Aggregate | `AgentConnections.Answer` | one entry `connected` with its `TokenScope` (space, reading or generation), or `refused` |
| Refusal | Exception | `WebSignInRequired` (403) | an agent, a token or a program: nobody connects an agent but a person |
| Refusal | Exception | `AgentNotWaiting` (404, new) | no agent of this name waits for this person |
| Refusal | Exception | `NotATeamSpaceMember`, `ReaderMayNotChange` (403) | the person gives more than they have |

Rules:

- **Only one's own agents.** The page shows the agents whose token names the person who opens it. The link of somebody else shows nothing to connect, and followed to the
  end it lends their agent nothing: its calls name another person than the token.
- **Then the sign-in goes on.** `GET /api/my-agents/sign-in` gives the address of the provider with what the gateway asked, all of it or a refusal, and the browser leaves for it. An agent already
  connected shows no form: the person continues with one click, once told that a link somebody sent them is not for them.

## Serve the call of an agent

Trigger: any call to Foundry that carries `X-Foundry-Agent`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `IdentifyAgent` (new) | the person of the token, `Agent: AgentReference` read from the header |
| Outcome | Value object | `TokenScope` | the space and the permission; every right of the person is then bounded by it |
| Refusal | Exception | `AgentNotConnected` (401, new) | not connected, refused, or of another person: the gateway asks the person again |
| Refusal | Exception | `AgentNotRecognised` (403, new) | a header Foundry cannot read, one beside a personal token, or a token of the client of API Foundry MCP without any header |
| Refusal | Exception | `AgentMayNotPropose`, `AgentNotAccepted`, `AgentSpaceClosed` (403, new) | the right was not ticked, no agent calls this route, the person has left the space |
| Refusal | Exception | `AgentConnectionsUnreadable` (503, new) | the journal cannot be read: every agent is refused, the people are not |

Rules:

- **Closed by default.** A route opens to an agent only when `PersonalTokenRoutes` names it.
- **Read again at every call**, on every replica: a right the person loses stops the agent at its next call.
- **The catalogue is that of the person**: an agent finds the APIs its person reads, whatever the space; the context of a team and what it proposes are those of the one space.

Not yet: a connection is changed and taken back from « Mes agents », and a proposal names its person, not the agent.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Present an agent | #1110 |
| Connect or refuse an agent | #1110 AC-01 to AC-04 |
| Serve the call of an agent | #1110 AC-01, AC-02, AC-03 |
