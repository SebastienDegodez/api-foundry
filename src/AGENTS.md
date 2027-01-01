# Architecture rules: use cases, contexts, CQS

Applies to every C# file under `src/`. This file is the single source of truth for these rules.

These rules are constraints, not suggestions. When in doubt, do not work around them: ask.

## 1. Dependency rule (Martin, Clean Architecture)

- `Domain` ← `Application` ← `Infrastructure` / `Api` / `Cli`. Dependencies point inward, never outward.
- The domain never depends on the application layer.

## 2. Application service or domain service?

One line: **an application service orchestrates a use case; a domain service makes a business decision.**

| | Application service (= the use case) | Domain service |
|---|---|---|
| Role | Entry point: loads aggregates, calls the domain, saves, coordinates side effects | Business logic that belongs to no single entity (several aggregates, cross-cutting calculation) |
| Depends on | Repositories, transactions, infrastructure ports | Domain types; if needed, an interface defined in the domain (e.g. a uniqueness check) |
| Layer | Application | **Domain** |
| Business rules | None | Yes |
| Does not | Decide what "insufficient funds" means | Load or save aggregates, or decide persistence, messaging, transactions |
| Test | Orchestration, call order, failure handling | Decisions, often with plain objects |

Three questions to decide:
1. Does it coordinate infrastructure for a use case? → orchestration.
2. Would a domain expert recognize the logic with the plumbing removed? → domain logic.
3. What does its test verify? Decisions → domain. Repository call order or message delivery → orchestration. Mocks alone do not decide the layer.

Where business logic goes, in order: **entity or value object first**, domain service as a last resort. Judge a `Manager`, `Helper` or `Processor` class by its dependencies and vocabulary, not its name. Transactions stay in Application. Uniqueness is guaranteed by a database constraint; an application-level check alone can race.

## 3. A use case is an entry point, not a building block

- A use case = one intention = one **Command** or one **Query** (CQS, Meyer; Fowler).
- A use case **never** depends on another use case: not injected, not instantiated (`new XxxUseCase(...)` is forbidden), not indirectly through another class.
- Logic shared between use cases is a business decision: it goes in the **domain** (rule 2), never in another use case.
- Chaining several steps: either the entry adapter (Api, Cli) sequences the use cases, or an orchestrating use case depends only on **ports, entities and domain services**. Call order and failure handling stay in the orchestrator.
- The Application layer stays thin: coordination, transaction, ports. No business rules (Evans; Fowler, Anemic Domain Model).

## 4. Repository or Gateway: where does the interface go?

- **`I…Repository` → Domain**, next to the aggregate. Collection-like vocabulary (`Add`, `Find`, `Remove`), a whole aggregate in and out (Evans; Vernon, IDDD ch. 12). The implementation lives in Infrastructure.
- **`I…Gateway`, `I…Source`, `I…Settings` → Application.** Files, AI, third-party APIs, read projections: what the use case needs from the outside world (Martin).
- Criterion: a whole aggregate with collection vocabulary = Repository. A projection, a file or external data = Gateway.
- The name follows the role: an interface that does not persist an aggregate is **never** named `Repository` (e.g. a read counter or a projection is a `…Gateway`, placed in Application).
- Project choice: Repository in Domain, not in Application. Martin's variant, which puts every data-access interface in the use case layer, is valid but **not used here**: do not mix the two.

## 5. A context reads another context through its published API

Vocabulary: Context Map (Evans, Vernon IDDD ch. 3).

- **Upstream**: exposes a published API = Open Host Service + Published Language. Form: a `<Context>.Contracts` project (one assembly per context) or a `<Root>.<Context>.Published` namespace (single assembly, the Foundry case). Below, "published" means either one.
  - **queries**, DTOs, published events and refusals (exceptions that depend only on `System` and the shared kernel);
  - no domain entity;
  - no outgoing dependency.
- **Downstream**: defines a port in its own `Application` (the downstream's language). The adapter in `Infrastructure` calls the upstream's published API (never one of its use cases) and **translates** into the downstream's model: this is the Anti-Corruption Layer (Evans; Vernon ch. 13).
- Forbidden from another context: calling an upstream use case, gateway, repository, table, or `internal` type (Fowler, Integration Database).
- A context catches only its own exceptions. The adapter that reads another context, Microcks or a repository translates their failures (a refusal, Microcks or the repository unavailable) into an exception of the downstream context. One refusal goes through untranslated: `MicrocksAccessRefusedException` of `Design.Published`, Microcks refusing the person who asks, so that they read the same refusal on every screen and no tolerant adapter takes it for a Microcks that is down. `Shared` holds no exception, except the refusals of the user's rights (`NotAnAdministratorException`, `NotATeamSpaceMemberException`, `ReaderMayNotChangeException`, `TrafficChangeMissingException`, `ContextManagementMissingException`, `ApiManagementMissingException`, `PersonalTokenRefusedException`, `PersonalTokenNotAcceptedException`, `TokenPermissionMissingException`, and those of an agent: `AgentNotConnectedException`, `AgentNotRecognisedException`, `AgentMayNotProposeException`, `AgentNotAcceptedException`, `AgentSpaceClosedException`, §11): they belong to no context. Each context's refusals live in its own `Published` namespace, so that the adapters (Infrastructure) of any context can raise them; only the owning context catches them: the Design refusals (`DivergenceNotFoundException`, `ContractNotSupportedException`, `MicrocksUnavailableException`, `RepositoryUnavailableException`, the traffic flow ones) in `Design.Published`, `AuditRulesNotReadableException` and `TeamFolderUnreadableException` in `TeamSpace.Published`, `ContractNotReadableException` and `ContractDeparturesNotFoundException` in `ContractAudits.Published`. The three exceptions X1 added for Contract governance (AuditRulesUnreadable, ImportedContractNotSupported, ImportedContractsUnavailable) already live in `ContractAudits`.
- `Published` holds queries, DTOs, published events and refusals: exceptions that depend only on `System` and the shared kernel.

## 6. CQS across contexts

- **Read**: synchronous query through the published API. No side effects.
- **Write**: a command changes **its own** context only, and one aggregate per transaction (Vernon ch. 10). Other aggregates are referenced by identity.
- Another context reacting: **domain event** (Vernon ch. 8, 13). The target context reacts with its own handler, eventually consistent. No direct call.
- A command receives its identifier (the client or the API service provides the `Guid`) and returns nothing; the API service calls the command use case, then the query use case to answer. A query changes nothing.
- A value the command itself computes (a branch name derived from the content, the address a forge answers) is never supplied by the caller. The caller passes an identifier it already has (a proposal and its team space, a contract and the digest of its preview); the command records what it computed in the journal it already writes (no new storage), publishes a domain event that carries it, and returns nothing; a query reads it back from that journal by the same identifier, and never computes it again (no AI, no Microcks: the journal entry keeps the identifier, an entry kept before it never matches). Precedent: `OpenPullRequestUseCase`, which publishes `PullRequestOpened`, which carries the pull request the forge opened, then `RetrieveOpenedPullRequestUseCase`; `RetrieveOpenedContractCorrectionUseCase` reads the contract changes journal by contract and previewed digest. A command that writes no journal (the pull request is the record of the change) has its query compute the value again from the identifier with reads only (no AI, no Microcks), then ask the forge: `RetrieveOpenedTeamFolderPullRequestUseCase` revises the team folder edit again for its branch and reads the pull request opened from it.
- No command is exempt. A scheduled pass run by a hosted worker receives a `PassId`, a record of the shared kernel (`Foundry.Domain.SharedKernel`) that wraps a `Guid`, which its worker creates for each pass. In the TeamSpace context the team space is the aggregate, so `TeamSpaceId` is the identifier of its own commands.

## 7. Namespaces and visibility (modular monolith, same solution)

- One namespace per context under Application: `Foundry.Application.Design`, `Foundry.Application.Proposal`, … plus `Shared`. Each context exposes its published API in `<Context>.Published` (queries, DTOs, published events and refusals).
- One namespace per context under Domain too, whatever the subfolder. `Foundry.Domain.ContractScores` is the exception, decided for its size: the score and its history stay there; `.Contract` holds what a contract declares, `.Grid` the criteria, `.Contributions` what Foundry and Microcks add. An architecture test keeps them one way.
- Visibility:

| Element | Visibility |
|---|---|
| Port implementations (adapters, concrete repositories) in `Infrastructure` | `internal`, registered by `Add<Context>Module()` |
| Use cases, Commands, Queries, ViewModels | `public` (Api and Cli call them from another assembly) |
| `I…Gateway` ports and `I…Repository` interfaces | `public` (Infrastructure implements them from another assembly) |
| Published API (`Published` or `Contracts`) | `public` |
| Helpers and technical types of a context | `internal` |

- Limit: with **a single assembly**, `internal` does not isolate one context from another. Only the namespace-based architecture tests (rule 8) guarantee it. One assembly per context would give compiler-enforced protection.
- The public class that implements a Published query, in the upstream context's Application (e.g. `TrafficObservations`, `TeamSpaceSettings`), is public, not a `*UseCase`, has no entry point, and is registered with `TryAdd` by every module that needs it (the first registration wins).
- What an adapter and an entry point both use, and no port describes, is in `Foundry.Toolkit`, public: the messages (`MessageBundle`), the settings (`FoundrySettings`), lenient JSON (`JsonTree`), the client of a Foundry instance (`FoundryInstance`). It holds no port, no adapter of a port and no business rule. What a single entry point uses stays in that entry point (`CommandFiles` in Cli, `HarUploadLimits` in Api).
- Wiring in the Host: one `Add<Context>Module()` method per context.

## 8. Executable guardrails

Architecture tests (NetArchTest), in `tests/.../Architecture/`. Every rule has a **known gaps** list that only shrinks (a new use case never joins it) and a **counter-example** proving the rule can fail.

Rules to maintain:

- no `*UseCase` takes another `*UseCase`, even through an intermediate class;
- `Domain` depends only on itself; `Application` only on `Domain`; `Application` uses no adapter and no entry point;
- domain services (the files of a `Services` folder of `Foundry.Domain`) reference no infrastructure port;
- a domain context uses only itself and the shared kernel;
- an Application feature uses another feature only through its `Published` namespace, or `Shared`; `Shared` may use a `Published` namespace;
- no Infrastructure adapter depends on a `*UseCase`, except composition roots (e.g. `ProposalModule`);
- adapters reach another context only through its `Published` namespace (or `Shared`): the rule denies by default, every folder of `Foundry.Infrastructure` is mapped to a context or listed as technical (a new unlisted folder fails), a type of a technical folder takes its context from the Application ports it implements, and only the static classes of `IServiceCollection` extension methods (the composition roots) are exempt, whatever their name;
- no use case in `Shared`;
- `Foundry.Infrastructure` exposes only its modules (a static class named `*Module` with an `Add*Module` `IServiceCollection` extension method); every other type, nested ones included, is `internal`, no folder is exempt, no known gap;
- `Foundry.Toolkit` uses no context of the domain, no other layer and no framework but the configuration abstractions (§7);
- Application catches only exceptions of its own feature, of `Shared`, of the domain and of `System` (the exception handlers and the type tests of a `when` filter are read from the IL); Infrastructure is exempt, it is where another context's failure is translated;
- `Published` depends only on the domain and itself, and contains no `*UseCase` and no domain entity; a published event implements `IDomainEvent` of `Foundry.SharedKernel.Events` (that interface alone: never the publisher), the one kernel besides the domain's it may reference;
- a command handler (any public method of a use case taking one `*Command`) returns nothing (`void` or `Task`), and its command carries an identifier (`Guid` or a `*Id`; in the TeamSpace context `TeamSpaceId` is that identifier, §6). The architecture test counts `TeamSpaceId` only for a command whose namespace is `Foundry.Application.TeamSpace` or below; in every other context the team space alone does not count;
- only use cases, handlers and `Published` hold a port;
- a use case that acts for a team space (a public method takes a `TeamSpaceId`, or a command or query carrying one or several) takes `IUserAuthorization` (§11). No known gap;
- a constructor of `Domain`, `Application` and `Infrastructure` takes at most six parameters (public and internal constructors of hand-written classes); services only: records and dependency-free data types are not counted.

ATDD approach: write the use case's acceptance test first, then the code that makes it pass.

## 9. Example: an orchestrator that instantiated several use cases

Before (forbidden):

```csharp
public sealed class GenerationPipeline   // were it in Application: an orchestrator of use cases
{
    private readonly InspectContractUseCase inspect;
    private readonly CheckDeliveryUseCase check;
    public GenerationPipeline(IContractReaderGateway reader, IProposalRepository proposals, DeliveryGate gate)
    {
        inspect = new InspectContractUseCase(reader);        // use case → use case
        check   = new CheckDeliveryUseCase(proposals, gate);
    }
}
```

After: each use case orchestrates with ports; the decision lives in the domain and is shared.

```csharp
// Domain: the decision (domain service or entity)
public sealed class DeliveryGate { public DeliveryVerdict Decide(Proposal proposal) { /* business rule */ } }

// Application: orchestration only
public sealed class CheckDeliveryUseCase(IProposalRepository proposals, DeliveryGate gate, IUserAuthorization user)
{
    public DeliveryVerdict Handle(CheckDeliveryQuery q)
    {
        user.RequireTeamMember(q.TeamSpaceId);   // first, before anything is read (section 11)
        return gate.Decide(proposals.Find(q.ProposalId, q.TeamSpaceId) ?? throw new ProposalNotFoundException(q.ProposalId));
    }
}

public sealed class GeneratePipelineExamplesUseCase(IExampleGenerationReads reads, IUserAuthorization user)
{ /* checks the right, reads through its port, decides through the domain: never a *UseCase */ }
```

The orchestration plumbing duplicated between use cases is thin; that cost is acceptable compared with coupling use cases together. If it becomes heavy, the orchestrator belongs in the entry adapter (Cli, Api): `Foundry.Cli.GenerationPipeline` sequences `GeneratePipelineExamplesUseCase`, `SubmitProposalUseCase`, `CheckDeliveryUseCase` and the others, each of which reads its own ports.

## 10. Project rules

- Put each use case in its own folder `src/Foundry.Application/<Feature>/<UseCase>/`, with its command or query and the view models only it returns; never in `Shared/`.
- Name a class `*UseCase` only when an entry point (`Foundry.Api`, `Foundry.Cli`) calls it.
- A downstream port holds only the methods its consumer calls and takes no `Gateway` suffix; `Gateway` is for what reaches the outside (Microcks, a forge, `.foundry/`, AI providers, OTLP, HAR, files).
- Never rebuild a domain value by reading a view model; read domain types.
- A decision journal is not an aggregate by default: its adapter checks the bound under the journal's lock; a short overrun under concurrency is tolerated, the next entry is refused.
- An effect that may fail without refusing the command is a domain event: the aggregate returns it, the use case publishes it after the save through the in-process dispatcher of `Foundry.SharedKernel.Events`; a failing handler is logged and the command is not undone.
- Never add MediatR, a command bus or a query bus. Register every domain event handler explicitly, without reflection.
- Give every constructor at most six parameters, and a use case at most five (architecture test); services only: records and dependency-free data types are not counted.
- Apply Object Calisthenics strictly in `Foundry.Domain`: at most two instance fields, no `else`, one level of indentation, first-class collections, wrapped primitives, no abbreviation.
- Move a type to its folder with `git mv` only.
- Go async end to end for every I/O: an async method returns `Task` or `ValueTask` and its caller awaits it; never `.Result`, `.Wait()`, `.GetAwaiter().GetResult()` or `async void`. The one exemption: the compiler's entry wrapper of an async `Main` (`<Main>`) waits for the task `Main` returns, as the process must; the architecture rule `Source_blocks_on_no_task` spares that generated method only, every wait written in the source still fails.
- Pass a `CancellationToken` from the entry point (`HttpContext.RequestAborted` in the Api, Ctrl+C in the Cli) through the use case down to every async port and adapter, as the last parameter; never create one in between (except a `WriteBudget`), never drop it.
- An Api endpoint that runs a command (anything that writes: journal, store, forge, commit, AI call) binds `IHostApplicationLifetime lifetime` and passes `lifetime.ApplicationStopping` to the use case; a query endpoint keeps the request token, as a `CancellationToken` parameter or `RequestAborted`. A command writes several things in sequence, and a client that leaves halfway would cancel the second write, leaving a decision journaled on a proposal still pending or an AI call billed without its audit entry, which a retry then duplicates. The Cli is unchanged: its Ctrl+C token is the user's own shutdown.
- An Api endpoint that answers a list which grows without end binds `Paging paging` and answers one page of it with `page` (`number`, `size`, `total`); the use case still reads the whole list. Its clients, the web UI (`askEveryPage`) and the Cli, read every page.
- A command finishes its writes once its first write is done: it calls `cancellationToken.ThrowIfCancellationRequested()` before its first write (journal entry, forge merge, save), then writes everything that follows (the other journal entries, the commit, the save) with the token of a `WriteBudget` of `Foundry.Application.Shared`, a token cancelled only after a few seconds (5 s by default), never with the stop token, whose cancellation at shutdown would cut the command between two writes and leave the journal and the store in disagreement. `using WriteBudget budget = WriteBudget.After(cancellationToken);` checks and starts it in one call; `new WriteBudget()` starts it where the first write is already decided (a forge merge that returned). Never use `CancellationToken.None` for this. A write skipped when nothing was kept (no commit without an entry) is not a write.
- Keep the domain synchronous and pure: entities, value objects and domain services take no `CancellationToken` and return no `Task`; only the `I…Repository` interfaces of `Foundry.Domain` may.
- A use case may take one read-only sources port (`I…Sources`, async) and, when the command needs one, a journal or forge facade over its writes, its events and the log of what it could not keep (precedents: `IPullRequestJournals`, `IContractChangeJournal`, `IDecisionJournals`, `IMergesOnForge`), only when its ports would otherwise exceed the five-parameter bound. Each is served by an internal Infrastructure forwarding adapter that decides nothing; the shared rules it feeds stay in the domain or in an internal static that takes ports as arguments or method groups.

## References

- Evans, *Domain-Driven Design*: Bounded Context, Context Map, Open Host Service, Published Language, Anti-Corruption Layer, Services, Repositories.
- Vernon, *Implementing Domain-Driven Design*: ch. 3 (Context Maps), ch. 8 (Domain Events), ch. 10 (Aggregates), ch. 12 (Repositories), ch. 13 (Integrating Bounded Contexts).
- Fowler: *PoEAA* (Service Layer), bliki *Integration Database*, bliki *Anemic Domain Model*, bliki *CommandQuerySeparation*.
- Martin, *Clean Architecture*: dependency rule, use cases (interactors), gateways.
- Meyer, *Object-Oriented Software Construction*: CQS.
- Jovanovic, *Application Services vs Domain Services in DDD* (milanjovanovic.tech): orchestration vs business decision.

## 11. Rights: checked by the use case, through one port

Checking the user's right is part of the use case (Martin). The entry point may refuse earlier, never instead.

- **Where a right goes** depends on where its answer comes from:
  - from the user's identity (the groups of their token: team spaces, the administrators' group, an agent's scope or consented space) → **security**: the port `IUserAuthorization` of `Application/Shared` (`TeamSpaces()`, `ChangeableTeamSpaces()`, `ChangeableTeamSpaces(api)`, `ManageableTeamSpaces(api)`, `AdministeredTeamSpaces()`, `AdministersTheInstance()`, `ConsentedTeamSpace()`, `RequireTeamMember`, `RequireChange`, `RequireAdministrator`, `RequireTokenPermission`), its refusals in `Shared` too;
  - from data Foundry keeps (the team that owns an API, the repositories bound to a team) → **domain**: a decision of an entity or value object (`ApiOwner.RequireChangeBy`), which the use case calls with the user's team spaces.
  What a group may do in a team space is such data: the domain decides it (`InstanceRights.HeldBy`: the roles, and the rights given on single APIs), and the port answers with it.
- **Changing is not reading.** A use case that changes something for a team space asks `RequireChange(space)`, or `RequireChange(space, api)` as soon as the change is about one API, which a reader may have been given (not the pull request that corrects or updates a contract: it rests on the audits or the traffic of the space, which ask a role); one that decides on a proposal finds it through `IProposalAccess.ToChangeAsync`, which asks it, or through `ToTakeFurtherAsync` when it brings the proposal closer to its contract, which also refuses an API no team owns; one that changes the traffic (« Traffic: Modify ») asks `RequireTrafficChange(space)`; one that decides from the team that owns an API looks for it among `ChangeableTeamSpaces(api)`, or among `ManageableTeamSpaces(api)` for what manages the API (« API: Manage »: its visibility, its recette address, the end of a version); one that decides who may do what in a team space (« Members: Manage ») asks `AdministeredTeamSpaces()`, or `AdministersTheInstance()`; one that decides what partners see (« Partners: Manage ») or changes the settings of a team space (« Team context: Manage », `RequireContextManagement(space)`) asks `AdministeredTeamSpaces()` alone, which administering the instance does not give; a query asks `RequireTeamMember` or `TeamSpaces()`.
- **One reading of the identity.** Only `Foundry.Infrastructure/Security` reads the claims, whatever brought the identity (bearer of the CLI, Microcks or an agent, session of the web page). No use case sees a token or a claim.
- **The API reuses the same port.** A route filter (`MapAdministration`) or the choice of the working team space (`CallerTeamSpace`) asks `IUserAuthorization`; it never rewrites the rule. No filter refuses a change to a reader: the use case does. The refusal reaches the client as ProblemDetails (403).
- **A personal token never gives more than its person, in one space.** `ClaimsUserAuthorization` bounds every answer of the port by the token, so a use case has nothing to add for it. A route is closed to tokens until `PersonalTokenRoutes` names it with its permission. `Administration` keeps the role its person has in the space, never what manages tokens, partner companies, pipelines or the instance: do not open such a route. A use case that opens a pull request or decides on a proposal asks `RequireTokenPermission(TokenAbility.Proposal)`; `RequireChange` asks Generation by itself.
- **A hosted worker** acts for the instance, not for a user: its command carries a `PassId` and no team space, so its use case needs no right. Outside a request the port sees an anonymous user and refuses; a worker that one day acts for a team space runs with the rights declared for its task, never with every right.
- **No exception.** Every use case of a team space follows the rule, without known gap: only `UseCaseKnownGaps.ActingForNoUser` names those that run for no user. The architecture rule names a command handler without the port, unless its command carries a `PassId`; it sees the port in the constructor, not its call, nor a query that saves through a repository of the domain: the acceptance scenarios refuse the user at the use case, without the route filter.
