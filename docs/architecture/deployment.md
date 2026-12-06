# Deployment

Kubernetes first (PRD §11 Déploiement, NFR-005, story #8). Deployment involves no bounded context: it is an operational concern of the entry points. This page states how Foundry runs and what it relies on; the chart's values and their defaults are listed in the [Helm chart README](../../foundry-app/src/main/helm/foundry/README.md), the local settings in [CONTRIBUTING.md](../../CONTRIBUTING.md).

## Images and chart

- `foundry-app/src/main/docker/` holds the Java native image (`Dockerfile.native-micro`) and the JVM image (`Dockerfile.jvm`, from the Quarkus `fast-jar`). Both run as a non-root user on port 8080. The release workflow now publishes the .NET Native AOT image instead (`dotnet/deploy/Dockerfile --target api`, chart in `dotnet/deploy/helm/foundry/`).
- `foundry-app/src/main/helm/foundry/` is the Helm chart, next to the module that builds the image. It deploys a stateless `Deployment` (replicas, bounded CPU and memory), a `Service` with the HTTP port and the OTLP ports 4317 (gRPC) and 4318 (HTTP), and an `Ingress` for the web page. The capture sidecar (PRD N09) will have its own chart.

## Secrets

The chart never creates a `Secret` and its values hold no secret: they name an existing `Secret` and its key. The pod mounts that key as a read-only file and Foundry receives only the file path (`foundry.github-app.private-key-path`, `foundry.azure-devops.token-path`, `foundry.oidc.client-secret-path`, `foundry.microcks.client-secret-path`, `foundry.ai.openai.key-path`, `foundry.traffic.tokens-path`). The values schema refuses any other key under `githubApp`, `azureDevOps`, `oidc` and `microcks`. `foundry-app` turns the OIDC client secret file into the Quarkus OIDC client secret at start-up.

## Authentication

`oidc.authServerUrl` is required: Foundry does not start without its OIDC provider, and the chart refuses to render without it. Every path but the probes and the static `/component/*` needs an identity: an anonymous browser is sent to the provider's sign-in, an API call carries a bearer token whose `groups` claim lists the caller's team spaces ([team spaces and identity](context-map.md#team-spaces-and-identity)). Behind the ingress, Foundry trusts the `X-Forwarded-*` headers so that the sign-in redirect keeps the browser's scheme.

A bearer token is accepted only when its `aud` claim names `oidc.audience` (`microcks-foundry` by default), so that a token issued for another client of the same realm is refused. It stays equal to `oidc.clientId`, since the page's own sign-in checks the same audience on its ID token. A client that calls the API with a bearer token needs an *Audience* mapper writing that audience into its access tokens: Microcks' UI client when integrated ([Microcks integration](../domain/event-model/microcks-integration/README.md)), an API client's own. Integrated, `hostOrigins` lists Microcks' exact origin: Foundry answers cross-origin calls from it alone, without credentials (a bearer token, never a cookie); empty, no other origin may call Foundry.

## Storage

- **Team spaces.** `teamSpaces.volume` is mounted read-only as `foundry.team-spaces.directory` (for instance a `PersistentVolumeClaim`). Empty, an `emptyDir` leaves every team space without settings or dictionaries. Foundry never writes there: a change to a team folder leaves as a pull request a person opens (E5.3).
- **Decision journal, team memory, AI calls.** `foundry.decisions.directory` is the only directory Foundry writes, each journal appended under a file lock: per team space, `decisions.jsonl` (story #59), `memory.jsonl` and `memory-discards.jsonl` (E4.2), `ai-calls.jsonl` (E4.5), the AI outputs written once, one document per provider and API version under `ai-outputs/`, written whole beside the former then moved in place under the lock of `ai-outputs.lock` (E1.7), `audits.json`, the last audit of each contract, written whole beside it then moved in place under the lock of `audits.lock`, and `proposals/<SHA-256 of the id>.json`, one proposal each, written the same way under `proposals.lock` and forgotten after the team space's retention (EP-008-S06). The chart mounts `decisions.volume` there, writable and shared by every replica (a ReadWriteMany `PersistentVolumeClaim` whose file system honours locks); with more than one replica the chart refuses to render without it. With one replica and no volume, an `emptyDir` keeps them only for the life of the pod. Team memory reaches the team's repository only as a pull request a person opens.
- **Proposals.** Every replica serves the same proposals from the shared directory, and a restart keeps them (EP-008-S06). Each request reads the proposal's file; a save of a proposal whose file changed, or was forgotten, since that request read it is refused with `ProposalChangedMeanwhile` (HTTP 409, reload then decide again), so no replica undoes another's decision or approval. Every replica forgets, every ten minutes (`foundry.proposals.purge-interval`), the proposals submitted before the team space's retention (`traffic.retentionDays`, 7 days by default, H3).
- **Session affinity.** What a replica received stays its own: the traffic it shows, a contract-from-traffic preview until its download (15 minutes), and the follow-up of an automatic merge it started. The chart therefore still pins a client to one replica by default (`Service` session affinity, plus the ingress controller's own affinity, set through `ingress.annotations` or `service.annotations`).
- **Received traffic** stays in the replica's memory for its retention, never in a repository (§11 Données). With several replicas, a Collector reaches one of them, and each replica shows the traffic it received.

## Health probes

SmallRye Health, served by `foundry-app`. Liveness (`/q/health/live`) and readiness (`/q/health/ready`) depend on Foundry alone: readiness checks only that a configured GitHub App key file is readable. Microcks reachability is a wellness check (`/q/health/well`): it reports Microcks unreachable without ever taking Foundry out of service (PRD §11 Innocuité, NFR-003). Foundry never registers anything in Microcks, so Microcks starts without Foundry. What a probe reads outside the process is read by plain-Java probes of `foundry-infrastructure`.

## Outbound systems

Each external system is optional; one that does not answer is reported on the page (« Microcks indisponible », « GitHub indisponible », « Azure DevOps indisponible ») while every other source stays usable. Every URL is explicit, never learned from another system, and HTTPS whenever a secret travels; a plain HTTP URL where a secret is set stops the start.

- **Microcks** ([contracts imported in Microcks](../domain/event-model/microcks-contracts/README.md), [API ownership](../domain/event-model/api-ownership/README.md)). `GET` requests only, as a read-only service account (`microcks.clientId`, `foundry-reader` by default). When Keycloak protects Microcks, Foundry takes a client-credentials token at `microcks.tokenUrl`.
- **GitHub** ([pull request delivery](../domain/event-model/pull-request-delivery/README.md)). One GitHub App (`githubApp.appId`, its private key in an existing Secret) on `githubApp.apiUrl` (github.com or a GitHub Enterprise Server). Per request, a short-lived installation token limited to one repository and to the rights the request needs. A missing or bad key stops the start.
- **Azure DevOps** ([pull request delivery](../domain/event-model/pull-request-delivery/README.md)). One identity: a personal access token or a bearer token (`azureDevOps.tokenKind`), read again at each exchange so that a rotated token is taken without a restart, on `azureDevOps.apiUrl` (dev.azure.com or an Azure DevOps Server). A missing token or unknown token kind stops the start.
- **Automatic merge** (E4.3, [automatic merge](../domain/event-model/automatic-merge/README.md)): the forge's protections are the last guard, so neither the GitHub App nor the Azure DevOps identity may be on a ruleset, branch protection or policy bypass list (see the chart's README).
- **Repository access** is deny by default: a team space reaches only the repositories its `.foundry/config.yaml` names and an administrator bound to it, checked before the forge is asked (§11 Isolation). An administrator binds repositories to team spaces with `teamSpaces.githubBindings` and `teamSpaces.azureDevOpsBindings`; they also tell who owns each API (API ownership). A repository a team names in its own settings without a binding is never read nor written.
- **AI engines** ([AI provider administration](../domain/event-model/ai-provider-administration/README.md), [AI gap filling](../domain/event-model/ai-gap-filling/README.md)). Off by default, enabled only by the instance's settings: GitHub Copilot CLI (its token from `COPILOT_GITHUB_TOKEN` or `GH_TOKEN`, never `GITHUB_TOKEN`) or an OpenAI-compatible endpoint (its key a mounted file). Each provider names the team spaces it serves. The Administration screen is open only to the OIDC group `foundry.admin.group`.

## Traffic reception sizing

The OTLP receiver ([traffic reception](../domain/event-model/traffic-reception/README.md)) listens on ports 4318 and 4317 of the pod. Its team tokens are a file mounted from an existing Secret; without it every export is refused (deny by default). `FOUNDRY_OTLP_ENDPOINT` is the address the Sources screen tells a team's Collector to export to.

Its default bounds are sized for the chart's 512 MiB pod (heap 384 MiB, `-XX:MaxRAMPercentage=75`):

- 16 MiB of request and inflated bytes in flight across 8 exports, 8 MiB for one team space; an export's bytes are held until its spans leave the queue, so that the budget bounds the queue too (4 096 spans by default, one team space at most half).
- A parsed export keeps about 45 bytes a span and 115 an attribute or array element beyond their text: some 60 MiB for the largest export, about 130 MiB for the exports in flight together. A gzip export from 256 KiB declared reserves about 8.25 MiB, more than half the budget, so such exports run one at a time; batches of 2 048 spans (`send_batch_size` and `send_batch_max_size`, as the Sources screen shows) keep exports small enough to run side by side.
- Received traffic: at most 1 000 receptions and 8 M characters per team space, 32 M characters in all (32 to 64 MiB).
- Contracts previewed from traffic: kept 15 minutes for their download, the 10 latest of a team space, 16 M characters in all (16 to 32 MiB).
- Connections: 1 024 in all, 32 from one remote address (`otlp.maxConnections`, `otlp.maxConnectionsPerAddress`). Behind a load balancer or a NAT that hides the Collectors' addresses, raise the latter up to the former, or keep client addresses (`externalTrafficPolicy: Local`).

That leaves about 190 MiB of heap to Quarkus and the screens. Raise the bounds with the pod's memory (`FOUNDRY_OTLP_HTTP_*`, `foundry.traffic.*`).
