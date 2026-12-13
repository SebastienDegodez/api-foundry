# Deployment

Kubernetes first (PRD §11 Déploiement, NFR-005, story #8). Deployment involves no bounded context: it is an operational concern of the entry points. This page states how Foundry runs and what it relies on; the chart's values and their defaults are described in [values.yaml](../../deploy/helm/foundry/values.yaml) and checked by [values.schema.json](../../deploy/helm/foundry/values.schema.json), the local settings in [CONTRIBUTING.md](../../CONTRIBUTING.md).

## Images and chart

- `deploy/Dockerfile` builds `Foundry.Api` and `Foundry.Cli` with Native AOT and puts them on Ubuntu's chiseled runtime-deps base: no shell, no package manager, a non-root user (1654). Target `api` is the server image (HTTP on 8080, OTLP on 4318 and 4317), which the release workflow publishes; target `cli` holds the `foundry` command line; target `binaries` exports both executables. Native AOT builds for the architecture of the machine that builds.
- `deploy/helm/foundry/` is the Helm chart. It deploys a stateless `Deployment` (replicas, bounded CPU and memory), a `Service` with the HTTP port and the OTLP ports 4317 (gRPC) and 4318 (HTTP), and an `Ingress` for the HTTP API. The web page (`webui/`) is static and served apart, for instance by an nginx as in `samples/docker-compose/`. `samples/kind/install.sh` installs the chart on kind; the capture sidecar (PRD N09) will have its own chart.

## Key settings

The settings an operator sets first, by system. Each Helm value becomes the environment variable beside it; a secret is always a file mounted from an existing `Secret`, never a value.

| System | Helm value | Variable | Role |
|---|---|---|---|
| OIDC (sign-in) | `oidc.authServerUrl` | `FOUNDRY_OIDC_AUTH_SERVER_URL` | Issuer of the people's tokens; required |
| | `oidc.audience` | `FOUNDRY_OIDC_AUDIENCE` | Audience every bearer token must name |
| | `adminGroup` | `FOUNDRY_ADMIN_GROUP` | OIDC group of the instance's administrators |
| | `hostOrigins` | `FOUNDRY_HOST_ORIGINS` | Microcks' origin, when Foundry is embedded in it |
| Microcks | `microcks.url` | `FOUNDRY_MICROCKS_URL` | Microcks base URL |
| | `microcks.tokenUrl` | `FOUNDRY_MICROCKS_TOKEN_URL` | Token endpoint of Microcks' realm; empty: Microcks without OIDC, read anonymously |
| | `microcks.clientId` | `FOUNDRY_MICROCKS_CLIENT_ID` | Read-only client (`foundry-reader`) |
| | `microcks.existingSecret` | `FOUNDRY_MICROCKS_CLIENT_SECRET_PATH` | Its client secret |
| | `microcks.consoleUrl` | `FOUNDRY_MICROCKS_CONSOLE_URL` | Microcks as the browser reaches it: the links to its test launcher and the address of the mock of an API on the page of an operation; empty: `microcks.url` gives the address of the mock |
| GitHub App | `githubApp.appId` | `FOUNDRY_GITHUB_APP_ID` | App ID; empty: no GitHub repository |
| | `githubApp.existingSecret` | `FOUNDRY_GITHUB_APP_PRIVATE_KEY_PATH` | The App's PEM private key |
| | `githubApp.apiUrl` | `FOUNDRY_GITHUB_URL` | github.com or a GitHub Enterprise Server API |
| | `githubApp.installUrl` | `FOUNDRY_GITHUB_APP_INSTALL_URL` | Link a team follows to install the App |
| | `teamSpaces.githubBindings` | `FOUNDRY_GITHUB_TEAM_BINDINGS` | Owners or repositories each team space may reach (deny by default) |
| Azure DevOps | `azureDevOps.existingSecret` | `FOUNDRY_AZURE_DEVOPS_TOKEN_PATH` | The token; empty: no Azure DevOps repository |
| | `azureDevOps.tokenKind` | `FOUNDRY_AZURE_DEVOPS_TOKEN_KIND` | `pat` or `bearer` (Microsoft Entra) |
| | `azureDevOps.apiUrl` | `FOUNDRY_AZURE_DEVOPS_URL` | dev.azure.com or an Azure DevOps Server |
| | `teamSpaces.azureDevOpsBindings` | `FOUNDRY_AZURE_DEVOPS_TEAM_BINDINGS` | Organizations, projects or repositories each team space may reach (deny by default) |

Planned ([#464](https://github.com/SebastienDegodez/api-foundry/issues/464)): cookie sign-in gives Foundry two confidential OIDC clients, each with a client secret or a private key (JWK): one for the people's sign-in, one to read Microcks with the person's identity.

## Secrets

The chart never creates a `Secret` and its values hold no secret: they name an existing `Secret` and its key. The pod mounts that key as a read-only file and Foundry receives only the file path (`foundry.github-app.private-key-path`, `foundry.azure-devops.token-path`, `foundry.microcks.client-secret-path`, `foundry.ai.openai.key-path`, `foundry.traffic.tokens-path`). The values schema refuses any other key under `githubApp`, `azureDevOps`, `oidc` and `microcks`. Foundry only checks bearer tokens and has no OIDC client secret: the web page signs in itself, with PKCE.

## Authentication

`oidc.authServerUrl` is required: Foundry does not start without its OIDC provider, and the chart refuses to render without it. Every path but the probes needs an identity: an API call carries a bearer token whose `groups` claim lists the caller's team spaces ([team spaces and identity](context-map.md#team-spaces-and-identity)); without one it is answered 401. The web page signs the person in at the provider (Authorization Code with PKCE) and sends that token.

A bearer token is accepted only when its `aud` claim names `oidc.audience` (`microcks-foundry` by default), so that a token issued for another client of the same realm is refused. It stays equal to `oidc.clientId`, since the page's own sign-in checks the same audience on its ID token. A client that calls the API with a bearer token needs an *Audience* mapper writing that audience into its access tokens: Microcks' UI client when integrated ([Microcks integration](../domain/event-model/microcks-integration/README.md)), an API client's own. Integrated, `hostOrigins` lists Microcks' exact origin: Foundry answers cross-origin calls from it alone, without credentials (a bearer token, never a cookie); empty, no other origin may call Foundry.

## Storage

- **Team spaces.** `teamSpaces.volume` is mounted read-only as `foundry.team-spaces.directory` (for instance a `PersistentVolumeClaim`). Empty, an `emptyDir` leaves every team space without settings or dictionaries. Foundry never writes there: a change to a team folder leaves as a pull request a person opens (E5.3).
- **Decision journal, team memory, AI calls.** `foundry.decisions.directory` is the only directory Foundry writes, each journal appended under a file lock: per team space, `decisions.jsonl` (story #59), `memory.jsonl` and `memory-discards.jsonl` (E4.2), `ai-calls.jsonl` (E4.5), the AI outputs written once, one document per provider and API version under `ai-outputs/`, written whole beside the former then moved in place under the lock of `ai-outputs.lock` (E1.7), `audits.json`, the last audit of each contract, written whole beside it then moved in place under the lock of `audits.lock`, and `proposals/<SHA-256 of the id>.json`, one proposal each, written the same way under `proposals.lock` and forgotten after the team space's retention (EP-008-S06). Also `proposed-contracts/<SHA-256 of the document>.json`, one contract proposed from the traffic each, structure only (FR-107, NFR-02), written the same way under its own `.lock` file, never overwritten and never forgotten (no retention). The chart mounts `decisions.volume` there, writable and shared by every replica (a ReadWriteMany `PersistentVolumeClaim` whose file system honours locks); with more than one replica the chart refuses to render without it. With one replica and no volume, an `emptyDir` keeps them only for the life of the pod. Team memory reaches the team's repository only as a pull request a person opens.
- **Proposals.** Every replica serves the same proposals from the shared directory, and a restart keeps them (EP-008-S06). Each request reads the proposal's file; a save of a proposal whose file changed, or was forgotten, since that request read it is refused with `ProposalChangedMeanwhile` (HTTP 409, reload then decide again), so no replica undoes another's decision or approval. Every replica forgets, every ten minutes (`foundry.proposals.purge-interval`), the proposals submitted before the team space's retention (`traffic.retentionDays`, 7 days by default, H3). Every replica also asks the forge, every ten minutes (`foundry.proposals.follow-up-interval`, env `FOUNDRY_PROPOSALS_FOLLOW_UP_INTERVAL`), how each pull request of the delivered examples journals still open stands; a pull request settles once whatever the replica.
- **Catalogue of the portal.** One replica at a time projects the catalogue (FR-101, FR-102): at start, then every ten minutes (`foundry.catalogue.projection-interval`, env `FOUNDRY_CATALOGUE_PROJECTION_INTERVAL`, zero switches it off), the replica that takes the lock `.catalogue/projection.lock` of the shared directory reads Microcks and replaces `.catalogue/internal.json` whole; the others skip their pass. Every replica serves the catalogue from that file, kept in its memory while the file keeps its last write time and length, five seconds at most: a pass of another replica is served at the next reading that sees the file change, and at the latest five seconds after it on a shared volume whose clock is coarse or whose attributes are cached (NFS); a pass that fails keeps the last one. Each page shows when the catalogue was last verified and is marked stale when that verification is older than the staleness threshold, strictly: `foundry.catalogue.stale-after` (env `FOUNDRY_CATALOGUE_STALE_AFTER`, chart value `catalogue.staleAfter`), seven days (`P7D`) by default, an ISO-8601 duration or a number and a unit (`7d`, `12h`); zero, negative or unreadable stops the start. The age is read at the clock of the replica that answers.
- **Session affinity.** What a replica received stays its own: the traffic it shows and the follow-up of an automatic merge it started. The chart therefore still pins a client to one replica by default (`Service` session affinity, plus the ingress controller's own affinity, set through `ingress.annotations` or `service.annotations`).
- **Received traffic** stays in the replica's memory for its retention, never in a repository (§11 Données). With several replicas, a Collector reaches one of them, and each replica shows the traffic it received. Only its counts are written (FR-102, FR-103, NFR-02): every ten minutes and at a clean stop, each replica writes, per team space, `traffic-counts/<replica>.json` in `foundry.decisions.directory`, one document per replica and per start holding the calls of each operation, field and divergence by hour, names and numbers only, written whole beside the former then moved in place, never rewritten without change. The catalogue projection, one replica at a time, sums them into `traffic-counts.json` for the team space, within its retention (`traffic.retentionDays`), and removes a replica's document once all its counts expired. Every replica reads that sum: the counts are the same on each and survive a restart; a brutal stop loses at most the last ten minutes of counts.

## Health probes

Served by `Foundry.Api` without a token: startup (`/q/health/started`), liveness (`/q/health/live`) and readiness (`/q/health/ready`) depend on Foundry alone, never on Microcks or a forge (PRD §11 Innocuité, NFR-003). Whether Microcks answers is shown on the Settings screen (`GET /api/microcks/connection`) without ever taking Foundry out of service. Foundry never registers anything in Microcks, so Microcks starts without Foundry.

## Outbound systems

Each external system is optional; one that does not answer is reported on the page (« Microcks indisponible », « GitHub indisponible », « Azure DevOps indisponible ») while every other source stays usable. Every URL is explicit, never learned from another system, and HTTPS whenever a secret travels; a plain HTTP URL where a secret is set stops the start.

- **Microcks** ([contracts imported in Microcks](../domain/event-model/microcks-contracts/README.md), [API ownership](../domain/event-model/api-ownership/README.md)). `GET` requests only, as a read-only service account (`microcks.clientId`, `foundry-reader` by default). When Keycloak protects Microcks, Foundry takes a client-credentials token at `microcks.tokenUrl`.
- **GitHub** ([pull request delivery](../domain/event-model/pull-request-delivery/README.md)). One GitHub App (`githubApp.appId`, its private key in an existing Secret) on `githubApp.apiUrl` (github.com or a GitHub Enterprise Server). Per request, a short-lived installation token limited to one repository and to the rights the request needs. A missing or bad key stops the start.
- **Azure DevOps** ([pull request delivery](../domain/event-model/pull-request-delivery/README.md)). One identity: a personal access token or a bearer token (`azureDevOps.tokenKind`), read again at each exchange so that a rotated token is taken without a restart, on `azureDevOps.apiUrl` (dev.azure.com or an Azure DevOps Server). A missing token or unknown token kind stops the start.
- **Automatic merge** (E4.3, [automatic merge](../domain/event-model/automatic-merge/README.md)): the forge's protections are the last guard, so neither the GitHub App nor the Azure DevOps identity may be on a ruleset, branch protection or policy bypass list.
- **Repository access** is deny by default: a team space reaches only the repositories its `.foundry/config.yaml` names and an administrator bound to it, checked before the forge is asked (§11 Isolation). An administrator binds repositories to team spaces with `teamSpaces.githubBindings` and `teamSpaces.azureDevOpsBindings`; they also tell who owns each API (API ownership). A repository a team names in its own settings without a binding is never read nor written.
- **AI engines** ([AI provider administration](../domain/event-model/ai-provider-administration/README.md), [AI gap filling](../domain/event-model/ai-gap-filling/README.md)). Off by default, enabled only by the instance's settings: an OpenAI-compatible endpoint (its key a mounted file) or GitHub Copilot CLI (its token from `COPILOT_GITHUB_TOKEN` or `GH_TOKEN`, never `GITHUB_TOKEN`; the chiseled image does not hold the CLI, so the chart does not offer it). Each provider names the team spaces it serves. The Administration screen is open only to the OIDC group `foundry.admin.group`.

## Traffic reception sizing

The OTLP receiver ([traffic reception](../domain/event-model/traffic-reception/README.md)) listens on ports 4318 and 4317 of the pod. Its team tokens are a file mounted from an existing Secret; without it every export is refused (deny by default). `FOUNDRY_OTLP_ENDPOINT` is the address the Sources screen tells a team's Collector to export to.

Its default bounds are sized for the chart's 512 MiB pod:

- 16 MiB of request and inflated bytes in flight across 8 exports, 8 MiB for one team space; an export's bytes are held until its spans leave the queue, so that the budget bounds the queue too (4 096 spans by default, one team space at most half).
- A parsed export keeps about 45 bytes a span and 115 an attribute or array element beyond their text: some 60 MiB for the largest export, about 130 MiB for the exports in flight together. A gzip export from 256 KiB declared reserves about 8.25 MiB, more than half the budget, so such exports run one at a time; batches of 2 048 spans (`send_batch_size` and `send_batch_max_size`, as the Sources screen shows) keep exports small enough to run side by side.
- Received traffic: at most 1 000 receptions and 8 M characters per team space, 32 M characters in all (32 to 64 MiB).
- Connections: 1 024 in all, 32 from one remote address (`otlp.maxConnections`, `otlp.maxConnectionsPerAddress`). Behind a load balancer or a NAT that hides the Collectors' addresses, raise the latter up to the former, or keep client addresses (`externalTrafficPolicy: Local`).

That leaves the rest of the pod's memory to the host and the screens. Raise the bounds with the pod's memory (`FOUNDRY_OTLP_HTTP_*`, `foundry.traffic.*`).
