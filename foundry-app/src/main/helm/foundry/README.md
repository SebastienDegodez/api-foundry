# Foundry Helm chart

Deploys Microcks Foundry beside Microcks, without depending on it (PRD §11 Déploiement, NFR-005, NFR-003).

```shell
kubectl -n foundry create secret generic foundry-oidc --from-file=client-secret=./client-secret
kubectl -n foundry create secret generic foundry-github-app --from-file=private-key.pem=./private-key.pem
kubectl -n foundry create secret generic foundry-microcks-reader --from-file=client-secret=./microcks-client-secret
helm install foundry foundry-app/src/main/helm/foundry --namespace foundry \
  --set oidc.authServerUrl=https://sso.example.com/realms/foundry \
  --set oidc.existingSecret=foundry-oidc \
  --set githubApp.existingSecret=foundry-github-app \
  --set microcks.url=http://microcks.microcks:8080 \
  --set microcks.tokenUrl=https://sso.example.com/realms/microcks/protocol/openid-connect/token \
  --set microcks.existingSecret=foundry-microcks-reader
```

The values never hold a secret: they name existing Secrets, whose keys the pod mounts as read-only files.

| Value | Default | Meaning |
|---|---|---|
| `oidc.authServerUrl` | (required) | Issuer URL of the OIDC provider, reachable from the pods. Its tokens carry a `groups` claim listing the caller's team spaces. |
| `oidc.clientId` | `microcks-foundry` | Client id of Foundry at the provider. |
| `oidc.audience` | `microcks-foundry` | Audience every bearer token must name in its `aud` claim; a token issued for another client of the realm gets `401`. Keep it equal to `oidc.clientId`: the page's own sign-in checks it on the ID token too. See [the default audience](#the-default-oidc-audience). |
| `oidc.existingSecret` | `""` | Secret holding the client secret; empty: a public client. |
| `oidc.clientSecretKey` | `client-secret` | Key of that Secret. |
| `hostOrigins` | `[]` | Integrated in Microcks (E5.6): the exact origins of the pages that load the web component and call Foundry with the person's bearer token, for instance `[https://microcks.example.com]`. Written exactly as the browser sends its `Origin` header: lowercase scheme and host, the port only when it is not the default. No `*`, no path, no regular expression, no IPv6 literal (the schema refuses them). Empty: no other origin may call Foundry. |
| `decisions.volume` | `{}` | Volume source of the decision journal directory (`<team space>/decisions.jsonl`, the proposals `<team space>/proposals/`, the last audits `<team space>/audits.json`, the AI outputs written once `<team space>/ai-outputs/`, and the other journals of a team space), mounted writable and shared by every replica, for instance a ReadWriteMany `persistentVolumeClaim: {claimName: foundry-decisions}`. Required when `replicaCount` > 1 (the chart refuses to render otherwise); empty with one replica: an `emptyDir`, lost with the pod. |
| `teamSpaces.volume` | `{}` | Volume source of the team spaces directory (one `<team space>/.foundry/` folder each), mounted writable (a first launch records its choices there, E5.6), for instance `persistentVolumeClaim: {claimName: foundry-team-spaces}`; empty: an `emptyDir`. |
| `githubApp.existingSecret` | `""` | Secret holding the GitHub App private key; empty: no key. |
| `githubApp.privateKeyKey` | `private-key.pem` | Key of that Secret. |
| `githubApp.installUrl` | `""` | Link of « Install GitHub App » at a team space's first launch (E5.6), `https://` only; empty: the page asks the team to see its administrator. |
| `teamSpaces.githubBindings` | `{}` | The GitHub owners (`owner/*`) or repositories (`owner/name`) each team space may name at its first launch, `{payments-team: [payments/*]}` (§11 Isolation); deny by default. They also make each API its team's: an API belongs to the team bound to the repository of its Microcks importer (the narrowest binding first), only that team changes it; an API of no bound repository is common. |
| `teamSpaces.azureDevOpsBindings` | `{}` | The Azure DevOps organizations (`organization/*`), projects (`organization/project/*`) or repositories (`organization/project/name`) each team space may name, `{claims-team: [contoso/Claims/*]}` (an Azure DevOps Server's collection in place of the organization); deny by default. Like `teamSpaces.githubBindings`, they make each API imported from those repositories its team's; names are compared regardless of case. An importer of another host (GitLab, a plain HTTP server) names no repository: its API is common. So does an Azure DevOps importer whose project or repository name holds a space (not supported yet), that names its repository by id, or whose path holds a `.` or `..` segment; Foundry logs a warning once per such importer (its name and why, never its URL). A binding with another number of segments than its forge names a repository by (`organization/project` without `/*`, `owner/name/other` on GitHub) stops the start, naming its setting. |
| `microcks.url` | `""` | Microcks base URL: reported by the wellness check, and its imported APIs offered as input contracts; empty: no Microcks source. |
| `microcks.tokenUrl` | `""` | Token endpoint of Microcks' Keycloak realm, reachable from the pods; never taken from Microcks; https whenever a secret is set. Empty: Microcks is read anonymously (no Keycloak). |
| `microcks.clientId` | `foundry-reader` | Read-only service account of Microcks: a client of its Keycloak realm, used with the client-credentials grant at `microcks.tokenUrl`. Foundry never writes to Microcks. |
| `microcks.existingSecret` | `""` | Secret holding that client's secret; empty: no secret (a Microcks without Keycloak). Requires `microcks.tokenUrl`. |
| `microcks.clientSecretKey` | `client-secret` | Key of that Secret. |
| `otlp.maxConnections` | `1024` | Connections the OTLP receiver keeps open in all; one that sends no request's headers within the read timeout (10 s) is closed. |
| `otlp.maxConnectionsPerAddress` | `32` | Connections from one remote address, so that one client cannot keep the other Collectors out. Behind a load balancer or a NAT where all Collectors share one address (SNAT, `externalTrafficPolicy: Cluster`), raise it up to `otlp.maxConnections`, or keep the client addresses (`externalTrafficPolicy: Local`). |
| `traffic.queueSpans` | `4096` | Spans the queue between the reception of exports and their keeping holds, in the replica's memory, at least 1; one team space holds at most half (2048 by default), beyond which its Collector is answered 429 and retries. An empty queue takes any one export, so a Collector batch larger than the queue, or than a team's half, enters only an empty queue; the Sources screen's batches of 2048 spans fit. |
| `replicaCount`, `resources`, `service.*`, `ingress.*` | see `values.yaml` | Replicas, bounded CPU and memory, ports (HTTP, OTLP 4317 and 4318), ingress host and affinity. |

The OTLP receiver holds at most 16 MiB of exports in flight (`foundry.otlp.http.in-flight-budget`). A gzip export reserves its size plus how far it may inflate: from 256 KiB declared, about 8.25 MiB, more than half the 16 MiB budget, so such exports run one at a time (the others answered 429 and retried); batches of 2 048 spans (`send_batch_size` and `send_batch_max_size`, as the Sources screen shows) keep exports small enough to run side by side. Raise the budget with the pod's memory ([deployment.md](../../../../../docs/architecture/deployment.md#traffic-reception-sizing)).

Only the probes (`/q/health/*`) answer without a token: an anonymous browser is sent to the provider's sign-in, an
API call needs a bearer token.

## Automatic merge: never on a bypass list

A team space that writes `autoMerge: true` beside `autoAccept: true` lets Foundry merge, without a person, the pull request Foundry opened onto a repository bound to that team alone (E4.3). Foundry asks the merge as any member would, and relies on the forge's protections to refuse what they forbid. So:

- the GitHub App must **not** be on the bypass list of any ruleset or branch protection of the bound repositories (no « Allow specified actors to bypass required pull requests », no ruleset bypass actor), and must not be granted `administration` rights;
- the Azure DevOps identity must **not** hold « Bypass policies when completing pull requests » nor « Bypass policies when pushing » on those repositories.

Otherwise a merge Foundry asks could pass a required review or a required check. Foundry merges only at the commit it pushed, gives a merge up after `FOUNDRY_AUTOMATIC_MERGE_MAX_AGE` (`P7D` by default), and retries every `FOUNDRY_AUTOMATIC_MERGE_INTERVAL` (`PT2M` by default, `0` turns the retries off). On GitHub it deletes the merged branch afterwards, as Azure DevOps does when it completes the pull request.

## The default OIDC audience

Foundry accepts a bearer token only when its `aud` claim names `oidc.audience`, `microcks-foundry` by default. Keep it equal to `oidc.clientId`: Foundry's own web page signs in with the authorization-code flow, and its ID token is checked against the same audience, so another value breaks that sign-in.

The page's own sign-in needs nothing more: its ID token names the client. A bearer token is another matter, since Keycloak does not write a client's id in the `aud` of its access tokens. So every client that calls the API with a bearer token needs an *Audience* mapper adding `microcks-foundry` to its access tokens:

- **Integrated in Microcks**, the person's token comes from Microcks' UI client (`microcks-app-js`): add the mapper to that client, and set `hostOrigins` to Microcks' origin. Without the mapper, every call of the module answers `401` although the person is signed in to Microcks.
- **API clients and the CLI** that take their own token: add the mapper to their client.

```shell
helm upgrade foundry foundry-app/src/main/helm/foundry --namespace foundry --reuse-values \
  --set oidc.authServerUrl=https://sso.example.com/realms/microcks \
  --set 'hostOrigins={https://microcks.example.com}'
```
