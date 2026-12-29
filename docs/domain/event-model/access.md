# Event model — Access

Context: Access (`Access`, Supporting). Access says what a person or the members of a group may do in a team space; the identity
provider says who a person is and which groups they belong to.

The detailed behaviour lives in one folder per feature:

| Feature | Queries and commands of this context | Read Models | PRD |
| --- | --- | --- | --- |
| [Roles in a team space](space-roles/README.md) | `DecideSpaceRole` (Command, an administrator of the space or of the instance gives a group or a person a role, or withdraws it), `ListSpaceRoles`, `ListTeamSpaces` (the spaces whose rights a person may read), `ListMyTeamSpaces` (the spaces of a person); the use cases of every context ask the rights the roles give | `SpaceRoles` | A2.1, A2.2, A2.3, A2.5 |
| [Rights on a single API](api-rights/README.md) | `DecideApiRight` (Command, an administrator of the space or of the instance gives a group or a person a right on one API, or withdraws it), `ListApiRights`, `ExplainApiRights` (why each has a right on an API) | `ApiRights` | A2.2, A2.3 |
| [Creation and name of a team space](space-creation/README.md) | `CreateTeamSpace`, `RenameTeamSpace` (Commands of an administrator of the instance), `ListTeamSpaces`, `ListMyTeamSpaces` (the spaces with their names) | `SpaceRegister` | A2.2, A2.3 |
| [Archive a team space](space-archives/README.md) | `ArchiveTeamSpace`, `RestoreTeamSpace` (Commands of an administrator of the instance), `ListArchivedSpaces`; every context asks `IArchivedSpaces` | `SpaceArchives` | A2.2, principle 7 |
| [Repositories of a team space](space-repositories/README.md) | `IKnownTeamSpaces` (whether Foundry knows a team space, asked by Team context before it attaches a repository to it) | none | A2.8 |
| [Assignment of an API to a team space](api-assignments/README.md) | on `ApiAssignmentDecided`, the rights given on the API alone are withdrawn in the spaces that lose it (`WithdrawReassignedApiRightsHandler`) | none | A4.1 |
| [Claim an API without owner](api-claims/README.md) | `IPersonAtTheWebPage` (the person signed in to the web page), `IRecognisedSpaces` (the spaces an administrator vouched for), `IRightsReadAgain` (the roles of the person, now), asked by Team context | none | A4.4 to A4.7 |
| [Personal token for the command line](personal-tokens/README.md) | `CreatePersonalToken` (Command of a person signed in to the web page), `RefreshPersonReading` (what the provider last said of them), `RevokePersonalToken` (their own, or an administrator's), `DecideTokenPolicy` (an administrator limits or closes the tokens), `RecordTokenUse` (once an hour), `CountTokenCall` and `GiveBackTokenCall` (600 calls a minute), `ListPersonalTokens`, `ListSpaceTokens`, `ListInstanceTokens`, `ReadTokenPolicy`, `IdentifyTokenBearer` (who a token stands for, and its limits) | `PersonalTokens`, `IssuedTokens`, `TokenPolicyJournal` | A6.1, A6.2, A6.3, A6.4, NFR-A04 |
| [Connect an agent](agent-connection/README.md) | `PresentAgent` (an agent calls API Foundry MCP), `ConnectAgent`, `RefuseAgent` (Commands of a person signed in to the web page, about their own agents), `ListWaitingAgents`, `IdentifyAgent` (what a person ticked for the agent of a call) | `AgentConnections` | A6.5, A6.8, A6.9 |
| [Ask again for a creation without making it twice](repeatable-calls/README.md) | `ReadFirstAnswer`, `StartRepeatableCall`, `EndRepeatableCall` (around any creation asked with an `Idempotency-Key`) | `RepeatableCall` | none |
| [Ask to join a team space](join-requests/README.md) | `AskToJoin`, `WithdrawJoinRequest` (Commands of a person signed in to the web page), `AcceptJoinRequest`, `RefuseJoinRequest` (Commands of an administrator of the space or of the instance), `ListJoinableSpaces`, `ListJoinRequests` | `JoinRequests` | A2.10, A2.11, A3.4 |
| [Identity provider](identity-provider/README.md) | `ReadIdentityProvider` (Query of an administrator of the instance, about themselves) | none | A1.7 |
| [Trusted forges](trusted-forges/README.md) | `DeclareForgeOrganisation`, `WithdrawForgeOrganisation` (Commands of an administrator of the instance signed in to the web page), `ListTrustedForges`, `IdentifyPipelineIssuer` (Query of a pipeline of Azure DevOps) | `TrustedForges` | EP-007, principle 7 |
| [Trusted pipelines](trusted-pipelines/README.md) | `AuthorisePipeline`, `RevokePipeline` (Commands of a person signed in to the web page who manages the API, or administers the instance), `ReadApiPipelines`, `ListTrustedPipelines`, `ReadPipelineContract` (Query of the pipeline itself) | `TrustedPipelines` | EP-007, principle 7 |
