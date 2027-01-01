# Connect an agent

An agent does nothing in API Foundry until its person has connected it. On « Connecter un agent », they read which agent asks, choose one team space, and tick what
it may do there: read, or read and propose. The agent does this and nothing else, within what its person may do at the time of each call. It never approves a proposal,
administers no token and does not change its own rights. It administers only what its person gave it on purpose, one API or the roles of the space, until a day.

Context: [Access](../access.md). The front of API Foundry MCP tells Foundry which agent calls ([ADR-001](../../../adr/adr-001-api-foundry-mcp-on-reshapr.md)); the
security (`IUserAuthorization`) applies what was ticked for every context. PRD: A6.5, A6.8, A6.9, A6.10, A6.11.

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
    ChangeAgentRights : its person lets it propose, or no longer
    GiveAgentAdministration : its person gives it one API, or the roles of the space, for some days
    WithdrawAgentAdministration : its person takes that back
    DisconnectAgent : its person, or an administrator of the instance, takes everything back
    RecordAgentUse : a call was served
    RecordAgentCall : a connected agent called, served or refused
    ForgetAgentCalls : every hour
  section Query
    ListWaitingAgents : the person opens the page
    IdentifyAgent : a call names its agent
    ReadAgentHistory : its person, or an administrator of the instance, opens what it did
    ListMyAgents : the person opens « Mes agents »
    ListInstanceAgents : an administrator opens the Administration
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

- **204 whoever calls.** Foundry refuses nobody here: the gateway refuses the token, and tells the agent where to sign in. Only a journal that cannot be read answers 503, and a token that comes more than 60,000 times in a minute 429; the front then lets no call through.
- **An agent waits one hour**, then asks again by calling again.
- **The client is what the provider writes** in `azp`, `client_id` or `appid`: no claim to configure. Two installations of one client are one agent.

## Connect or refuse an agent

Trigger: `POST /api/my-agents/connections`, body `{ "client": "claude-code", "space": "payments-team", "mayPropose": false }`,
with `"administration"` when the person gives something to administer (see « Give something to administer »), or `POST /api/my-agents/refusals`, body
`{ "client": "claude-code" }`. The page reads `GET /api/my-agents/waiting` first.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ConnectAgent`, `RefuseAgent` (new) | `Id`, `Client: AgentClient`; for a connection `Space: TeamSpaceId`, `MayPropose: bool`, `Administration: AdministrationGiven?` |
| Reads | Port | `IPersonSignedIn`, `IUserAuthorization` | the person signed in to the web page, their role in the space, whether they change something there |
| State change | Aggregate | `AgentConnections.Answer` | one entry `connected` with its `AgentRights` (space, reading or generation, what it administers until which day), or `refused`, with the name of the person and when |
| Refusal | Exception | `WebSignInRequired` (403) | an agent, a token or a program: nobody connects an agent but a person |
| Refusal | Exception | `AgentNotWaiting` (404, new) | no agent of this name waits for this person |
| Refusal | Exception | `NotATeamSpaceMember`, `ReaderMayNotChange` (403) | the person gives more than they have; `ApiManagementMissing`, `MembersManagementMissing` (403) for what they do not administer |

Rules:

- **Only one's own agents.** The page shows the agents whose token names the person who opens it. The link of somebody else shows nothing to connect, and followed to the
  end it lends their agent nothing: its calls name another person than the token.
- **Then the sign-in goes on.** `GET /api/my-agents/sign-in` gives the address of the provider with what the gateway asked, all of it or a refusal, and the browser leaves for it; a client other than the one `foundry.mcp.person-client` names is refused. An agent already
  connected shows no form: the person continues with one click, once told that a link somebody sent them is not for them.

## Serve the call of an agent

Trigger: any call to Foundry that carries `X-Foundry-Agent`.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `IdentifyAgent` (new) | the person of the token, `Agent: AgentReference` read from the header |
| Outcome | Value object | `AgentRights` | the space, the permission, and what it administers while the day it was given until is not over; every right of the person is then bounded by it |
| Refusal | Exception | `AgentNotConnected` (401, new) | not connected, refused, or of another person: the gateway asks the person again |
| Refusal | Exception | `AgentNotRecognised` (403, new) | a header Foundry cannot read, one beside a personal token, or a token of the client of API Foundry MCP without any header |
| Refusal | Exception | `AgentMayNotPropose`, `AgentNotAccepted`, `AgentSpaceClosed` (403, new) | the right was not ticked, no agent calls this route, the person has left the space |
| Refusal | Exception | `AgentMayNotAdminister` (403, new) | it was given nothing to administer, its last day is over, the token is not one the gateway obtained, or it reads the administration of something else |
| Refusal | Exception | `AgentConnectionsUnreadable` (503, new) | the journal cannot be read: every agent is refused, the people are not |

Rules:

- **Closed by default.** A route opens to an agent only when `PersonalTokenRoutes` names it.
- **Read again at every call**, on every replica: a right the person loses stops the agent at its next call.
- **The catalogue is that of the person**: an agent finds the APIs its person reads, whatever the space; the context of a team and what it proposes are those of the one space.

Not yet: a proposal names its person, not the agent.

## Show the agents connected

Trigger: `GET /api/my-agents` for the page « Mes agents »; `GET /api/admin/agents` for the zone « Agents connectés » of the Administration.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Query | `ListMyAgents`, `ListInstanceAgents` (new) | the person signed in to the web page; an administrator of the instance for the second |
| Outcome | View model | `ConnectedAgentsViewModel` (new) | for each: its reference, its client, its person, its space, whether it proposes, what it administers until which day, since when, and its last activity |
| Refusal | Exception | `WebSignInRequired`, `NotAnAdministrator` (403) | an agent reads neither list |

Rules:

- **The last activity is the last call served**, kept at most once an hour by `RecordAgentUse`, apart from the call: a refused call does not count, and one lost changes no right.
- **The person is told by the name they had** when they last gave the agent its rights.

## Change or disconnect an agent

Trigger: `PATCH /api/agents/{id}`, body `{ "mayPropose": false }`, or `DELETE` of the same path; both answer 204.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `ChangeAgentRights`, `DisconnectAgent` (new) | `Id`, `Agent: AgentReference`; for a change `MayPropose: bool` |
| State change | Aggregate | `AgentConnections.Change`, `AgentConnections.Disconnect` | one entry `connected` with the new `TokenScope`, or `disconnected`, with the name of who decided and when; none when the agent has the right already |
| Refusal | Exception | `AgentNotFound` (404, new) | not connected, or of somebody else |
| Refusal | Exception | `WebSignInRequired` (403) | an agent changes neither its rights nor those of another |
| Refusal | Exception | `NotATeamSpaceMember`, `ReaderMayNotChange` (403) | to give asks what connecting asks; to take back asks nothing |

Rules:

- **It counts from the next call on**, on every replica: `IdentifyAgent` reads the journal at each one. A call already accepted goes to its end.
- **An administrator of the instance disconnects any agent, and changes the rights of none**: only a person gives theirs.
- **A disconnected agent may ask again.** Its person finds it on « Mes agents » and answers on « Connecter un agent ». API Foundry MCP may keep the token of the person: it opens nothing for an
  agent that is not connected.

## Give something to administer

Trigger: `PUT /api/agents/{id}/administration`, body `{ "charge": "api", "api": "cart-api", "days": 7 }` or `{ "charge": "roles", "days": 7 }`, or `DELETE` of the
same path; both answer 204. The page that connects an agent sends the same body with the connection.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `GiveAgentAdministration`, `WithdrawAgentAdministration` (new) | `Id`, `Agent: AgentReference`; to give, `Administration: AdministrationGiven` (`Charge: AgentCharge`, `Days: int`) |
| Reads | Port | `ISpaceApis`, `IUserAuthorization` | the APIs of the space the person manages, and whether they manage its roles |
| State change | Aggregate | `AgentConnections.Administer`, `AgentConnections.AdministerNothing` | one entry `connected` with an `AgentAdministration` (`Charge`, `LastDay`), or without |
| Refusal | Exception | `AgentAdministrationTooLong` (422, new) | less than a day, or more than 30 |
| Refusal | Exception | `AgentNotFound` (404), `WebSignInRequired` (403) | not connected, or of somebody else; an agent gives itself nothing |
| Refusal | Exception | `ApiManagementMissing`, `MembersManagementMissing` (403) | the person gives only what they administer; to take back asks nothing |

Rules:

- **Never a side effect.** The page chooses nothing in advance, and an agent that proposes administers nothing by that.
- **One API or the roles of the space, never both, never the instance.** What is given next takes the place of what was given before.
- **Seven days unless the person says otherwise, 30 at most**, the last day in UTC included. The agent then reads and proposes as before.
- **What it may do.** With an API: its visibility within the company and the end of service of its versions. Making it public asks an administrator of the instance, so an
  agent never does it. An API that becomes internal again is read again by the partner companies it is open to: the page says so. With the roles: give a role of the space to
  a person or a group, or take it back; such a role stays after the last day, and the page says so.
- **Closed whatever it was given**: the rights on one API, the partner openings, the trusted pipelines, the recette address, the requests to join, the settings and every token.
- **It reads the administration of what it was given only**: the roles, or the visibility and the calendar of its API. To change something else is refused as to somebody who does not manage it.
- **With the token the gateway obtained only.** The name of an agent is no secret: another program of the person that writes `X-Foundry-Agent` by itself administers nothing.
- **Within its person at each call**: somebody who no longer manages the API or the roles stops their agent from doing it at its next call.

An agent administers by seven tools of API Foundry MCP, each a route of the HTTP API without any rule of its own:

| What it was given | Reads | Changes |
| --- | --- | --- |
| One API | `get_api_visibility`, `get_api_calendar` | `change_api_visibility` (never public), `announce_service_end` |
| The roles of the space | `get_space_roles` | `give_space_role`, `withdraw_space_role` |

Every agent lists them all; one that was given nothing, or something else, is refused with the reason, and told that its person gives the right on « Mes agents » (`AgentMayNotAdminister`); another team space than its own answers `NotATeamSpaceMember`. The
gateway cannot mark a tool that writes, so its description says « Changes data. », and to call it only when the person asked for this very change.

With API Foundry MCP, an agent its person lets propose also [proposes a change of a contract](../contract-evolutions/README.md#propose-a-change-of-a-contract),
which names the person and the agent. Not yet: the journals of the roles and of the APIs name the
person, not the agent, whose calls are in its own history.

## Keep and read what an agent did

Trigger: any call of a connected agent, once answered; `GET /api/agents/{id}/calls`, by pages, for « Ce qu'il a fait » in « Mes agents » and in the Administration.

| Step | Kind | Name | Fields |
| --- | --- | --- | --- |
| Trigger | Command | `RecordAgentCall` (new) | `Agent: PersonAgent`, `Entry: AgentHistoryEntry`: when, the operation as the contract writes it, the names its path holds, the right used, the outcome (`done`, `refused`, `failed`) |
| Outcome | Port | `IAgentHistoryGateway` (new) | one line, unless the agent has 2,000 of that day |
| Trigger | Command | `ForgetAgentCalls` (new) | every hour, on every replica: deletes the calls over 90 days, of every agent |
| Trigger | Query | `ReadAgentHistory` (new) | `Agent: AgentReference`, the rows asked |
| Outcome | View model | `AgentHistoryViewModel` (new) | the calls, the last first, and how many are kept |
| Refusal | Exception | `AgentNotFound` (404) | an agent that never presented itself, or of somebody else for who does not administer the instance |
| Refusal | Exception | `AgentNotAccepted`, `WebSignInRequired` (403) | an agent does not read its own history, on this route nor by the use case; a token or a program does not either |
| Refusal | Exception | `AgentHistoryUnreadable` (503, new) | the calls cannot be read; the rights are unchanged |

Rules:

- **Never what a call or its answer held**: neither its query nor its body. What a person searched for is not in the history.
- **Apart from the call**: a storage that does not answer slows and refuses no agent; the calls lost meanwhile are told in the log.
- **A flood erases nothing.** Past 2,000 calls in a day, in UTC, the next ones of that day are not kept; those before stay. An agent that calls faster than the storage writes loses its own newest calls, not those of another; the log says it.
- **It outlives the connection**: the history of a disconnected agent is still answered to who knows its identifier; the pages list the agents connected only.

Not yet: the calls refused before Foundry knows the agent is connected (`AgentNotConnected`, `AgentNotRecognised`) are not in the history, nor those of a personal token.

## Traceability

| Slice | Issue and acceptance criteria |
| --- | --- |
| Present an agent | #1110 |
| Connect or refuse an agent | #1110 AC-01 to AC-04 |
| Serve the call of an agent | #1110 AC-01, AC-02, AC-03 |
| Show the agents connected | #1111 AC-01 |
| Change or disconnect an agent | #1111 AC-02, AC-03, AC-04 |
| Give something to administer | #1112 AC-01 to AC-05; #1138 AC-01 to AC-05 (by API Foundry MCP) |
| Keep and read what an agent did | #1113 AC-01, AC-02, AC-03 |
