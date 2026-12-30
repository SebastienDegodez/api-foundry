---
adr: 1
title: API Foundry MCP on the reShapr gateway
status: Proposed
chosen: reShapr gateway and control plane, rebranded image, configuration job, public front
decision: >
  We will ship API Foundry MCP as an image built FROM the reShapr gateway pinned by digest, with its elicitation pages
  and icon replaced, run beside reShapr's control plane and its own PostgreSQL, configured by a job through the
  control plane's API, and reached only through a front that exposes the MCP endpoint, its metadata and the
  elicitation pages.
supersedes: null
date: 2026-12-18
ratified_by: null
---

# ADR-001: API Foundry MCP on the reShapr gateway

**Status:** Proposed
**Date:** 2026-12-18

## Context

`docs/PRD-access.md` (decision « Serveur MCP ») wants an MCP server named API Foundry MCP that we
do not write: reShapr (Apache 2.0) without its web interface, in an image of Foundry's own, optional, with its own
PostgreSQL. Only reShapr's MCP gateway (the proxy) and its control plane are used. Nine questions are answered
before the search of APIs for agents is built. What follows was observed on the pinned images (the release
and digests are in `deploy/mcp/Dockerfile` and `samples/docker-compose/compose.yaml`), by reading their decompiled
classes and resources and by running them: `deploy/mcp/image.test.sh` and the profile `mcp` of the compose sample
with `samples/docker-compose/mcp/check.sh`. Agent tokens came from test JWTs signed with our own RSA key and, in the
sample, from a Keycloak client; Keycloak is the issuer.

## Decision

We will build `deploy/mcp/Dockerfile` FROM the reShapr gateway image pinned by digest. A JDK stage replaces, inside
the gateway's Quarkus fast-jar, the six Qute templates of the elicitation pages and the icon, and the image carries
reShapr's license and our notice in `/licenses`. The control plane is reShapr's image, unchanged and never exposed;
it keeps its data in a PostgreSQL of its own. An idempotent job applies the configuration through the control plane's
API at every start. A front (nginx in the sample, the ingress in the chart) exposes only `/mcp/`,
`/.well-known/oauth-protected-resource/` and `/elicitation/`, and drops the gateway's `X-Reshapr-*` response headers.
The address of the server is `/mcp/api_foundry/<exposition>`.

## Answers

### 1. The image: is replacing the template and the logo enough?

Yes, with two corrections to the starting hypothesis.

- The application jar is `/deployments/app/reshapr-<release>.jar` (Quarkus fast-jar). Its `templates/base.html` and
  `templates/ElicitationController/{form,complete,error,configError,tokenError}.html` carry the name: base.html for the
  title and the logo, each page for its own title. All six are replaced.
- The logo a browser receives is not the jar's `web/static/assets/reshapr-icon.png`: the web bundler copies it at
  build time into `/deployments/quarkus/generated-bytecode.jar`, at `META-INF/resources/static/assets/reshapr-icon.png`,
  and that copy is served. Both are replaced by a transparent pixel; the pages draw the API Foundry lockup
  (`docs/brand/lockup-light.svg`) inline, so no page names the icon's path.
- Qute reads the templates from the jar when the gateway starts: the rendered pages show our text (`image.test.sh`).
- Quarkus indexes the resources of each jar at build time (`quarkus-application.dat`): a file can replace an entry, never
  add one, and a template mounted on disk is not read. The Dockerfile fails when an entry it replaces is missing.
- The templates use the expressions the originals used, or fewer (the internal backend address and the identity
  provider's error message are no longer shown). Whether a new expression would render was not tried: the templates
  are type-checked when reShapr is built, not when we patch them.
- The form page of reShapr asks the person to paste a token, which the PRD forbids (no token handed over by hand). Ours asks nothing; the configuration
  never selects it (an elicitation secret with an OAuth client always goes to `/elicitation/connect`).

`image.test.sh` passes on our image and fails fourteen times on reShapr's own.

### 2. Does « reShapr » remain in what the agent or the person sees?

Not through the front. `check.sh` searches every header and body the agent and the person received, from the refusals
to the tool result: no `reshapr`. Without the front, these remain:

| Where | What | Answer |
| --- | --- | --- |
| Every tool call | `X-Reshapr-Upstream-Service-Time` response header; the plan's response header rules do not apply to it | Dropped by the front |
| Route `/mcp/<org>/<service>/<version>` | `X-Reshapr-Preferred-Endpoint` response header | Not used (the address names the exposition); dropped by the front |
| `/static/assets/reshapr-icon.png` | The path of the icon (its content is now a pixel) | No page links it; not routed by the front |
| `/api/version`, `/api/admin/registry`, `/q/health` | Release of the gateway; registry behind the gateway's admin key | Not routed by the front |
| Code mode and script tools | `Reshapr MCP Code Mode` preamble, `rs` host API | Not enabled (native tools only) |
| API key mode | `x-reshapr-key` request header | Not used (OAuth) |
| Logs | Startup lines and categories `io.reshapr` | Operators only; the banner is off |

What the agent sees otherwise: the server announces itself as `API Foundry MCP server` (reShapr appends `MCP server`
to the service name); the URL elicitation says « Please provide backend secret information by visiting the above
URL. », a fixed English sentence that names no product but speaks of a secret; refusals are bare 401 and 403. The
organization in the address cannot be `api-foundry`: the control plane accepts letters, digits and underscores only,
so the address is `/mcp/api_foundry/catalogue`, not the `/mcp/api-foundry/<exposition>` first wanted. The
resource metadata publishes the configured JWKS address as is: in production it must be the public one.

### 3. Agent tokens: discovery, connection, wrong audience

The gateway is a resource server only. Without a token it answers 401 with
`WWW-Authenticate: Bearer resource_metadata="http://localhost:7777/.well-known/oauth-protected-resource/mcp/api_foundry/catalogue"`,
and that document (RFC 9728) gives `resource` (the server's address), `authorization_servers`, `jwks_uri` and
`scopes_supported`. Results with test JWTs signed RSA by our own key and published as JWKS:

| Token | Answer |
| --- | --- |
| Right issuer, audience = the server's address, required scope, `typ` `at+jwt` | 200, `serverInfo.name` = `API Foundry MCP server` |
| Audience of another service | 403 |
| No audience | 401 `invalid_token` |
| Expired ten minutes ago | 401 `invalid_token` |
| Other issuer; other key; HS256 | 401 `invalid_token` |
| Required scope missing or another scope | 403 |

The audience is the canonical address of the exposition (`scheme://<gateway fqdn><path>`), as an MCP client sends it in
the `resource` parameter; static audiences can be added. `sub`, `iat`, `exp` and `aud` are required; RS and PS
algorithms only. A 403 carries no `WWW-Authenticate: error="insufficient_scope"`, so a client cannot ask for more
scope by itself. In the sample, Keycloak's `foundry-mcp-check` client stands in for Foundry: a Keycloak token for the
Foundry API is refused (403), a forged one too (401).

The reference TypeScript MCP SDK, given the sample's agent token, connects with its latest protocol revision, lists
the two tools and receives the first call's elicitation as its own `UrlElicitationRequiredError`.

To validate with Keycloak: access tokens as JWT, not encrypted, signed
RSA (no ECDSA), `aud` set from the `resource` parameter to the server's address, `iat` present, the JWKS reachable by
the gateway. **To verify:** the connection of a real Claude Code; it needs an authorization server it can register
with (dynamic registration or Client ID Metadata Documents), which Keycloak's sample realm does not offer yet (Client ID Metadata Documents are an experimental Keycloak feature).

### 4. Elicitation toward the Foundry API

The whole flow runs in `check.sh`: the first `tools/call` answers the JSON-RPC error `-32042` with one URL-mode
elicitation `http://localhost:7777/elicitation/connect?elicitationId=…`; that page redirects the browser to Keycloak
(client `foundry-mcp`, confidential, its secret read from the gateway's environment by `${env:FOUNDRY_MCP_CLIENT_SECRET}`,
never stored by the control plane); the person signs in; the callback exchanges the code, keeps the token and shows
« Your agent is connected to API Foundry »; the same `tools/call` then returns the backend's answer. The backend was
a recording stand-in for the Foundry API, which cannot be built in this environment: it showed the call carried the
person's token (`azp` `foundry-mcp`, audience the Foundry API, their groups),
never the agent's: the gateway strips `Authorization` and `Cookie` from the agent's request, and does not pass the
backend's `Set-Cookie` back. No answer of the session carries a token.

Limits seen:

- **No binding between the agent and the person who signs in.** An agent of karim, whose elicitation link was opened
  by nadia, called the Foundry API with nadia's token (her groups). Anyone who opens an agent's link lends it their
  rights: a phishing path against the rule that an agent acts only with its person's rights. Closed in Foundry
  (answer 9), before an agent may write.
- The authorization request carries neither PKCE nor `scope` (the scopes of the configuration are ignored); the state
  is the elicitation id.
- No refresh token: when the Foundry API answers 401, the gateway forgets the token and elicits again.
- **To verify:** the same flow against the Foundry API itself (`check.sh` on the sample with its own image).
- The consent screen is the identity provider's (Keycloak); the gateway's pages only
  start and close the connection. **To verify:** how Claude Code renders a URL elicitation.

### 5. Configuration by a job

`samples/docker-compose/mcp/configure.py` (standard library, run with the control plane image's Python) applies
`mcp/api-foundry-mcp.json`: with the control plane's admin key (`x-reshapr-api-key`, from a secret) it creates the
account `foundry-mcp-config`, the organization `api_foundry`, the membership and the quotas, then takes a delegated
token of that account for the rest: the contract imported as service « API Foundry », the elicitation secret, the
plan (backend, two operations, issuer, JWKS, header rules, audit), the exposition `catalogue` on the default gateway
group. Each object is found by name first: two runs in a row create then update; after PostgreSQL was dropped, one
run brought the server back. In the sample it runs at each `up` and when compose restarts the control plane
(`depends_on … restart: true`, tested), not when the control plane's process restarts by itself; in the chart it will
be a Job, or a sidecar of the control plane, so that it follows every start. The gateway stops when the control plane
is unreachable at its own start (`restart: on-failure` in the sample); once started it serves without it.

The gateway authenticates to the control plane with a gateway token. The tokens set by
`reshapr.default-gateway-tokens` belong to reShapr's built-in organization, are valid until 24 December 2027 whatever
is set, and are stored in clear in PostgreSQL. A token of our organization can be created by the API, valid 90 days
at most. The control plane's service accounts sign in with Kubernetes service account tokens only.

### 6. Secrets, keys and the database

- Tokens obtained by elicitation live only in the gateway's memory (embedded Infinispan, replicated between gateway
  replicas over JGroups, unencrypted unless a keystore is mounted): in the MCP session (forgotten after five idle
  minutes) or, for stateless clients, per `issuer|subject` for one hour whatever the token's own lifetime. Restarting
  every gateway replica loses them: people connect again. They are never in PostgreSQL (its tables hold none). The
  lifetimes are read from the gateway's cache configuration and code, not timed.
- PostgreSQL holds the configuration: organizations, users, gateway tokens (in clear), services and their contracts,
  plans, expositions, secrets encrypted with AES-256-GCM by `RESHAPR_ENCRYPTION_KEYS_<kid>` (rotation by a new kid and
  `/api/admin/encryption/rotate`), quotas, registered gateways. Losing it loses only what the job writes back; the
  running gateways keep serving their expositions while the control plane is down (tested). Losing the encryption key
  makes stored secrets unreadable; ours only holds a reference to the gateway's environment.
- The control plane's jar ships an RSA signing key (« must be changed before going live ») and its configuration ships
  default admin, gateway and encryption keys: all are replaced. The sample makes a new signing key at each start
  (only the job's two-hour tokens depend on it); a token signed with the shipped key is then refused (tested).

### 7. Resources at rest

Measured with `docker stats` a minute after `check.sh`, memory-limited containers: control plane about 250 MiB (limit
400 MiB), gateway about 200 MiB (limit 320 MiB), PostgreSQL about 45 MiB, nginx 5 MiB; CPU under 1 % each. Without a
limit both JVMs size their heap to 80 % of the machine's memory; with the sample's `JAVA_MAX_MEM_RATIO` of 25 and no
limit, about 350 MiB and 280 MiB. Each image is
about 780 MB (about 240 MB compressed); the database about 9 MB. Under load: **to verify**.

### 8. Read-only and writing tools

No. The tools the gateway lists carry `name`, `description`, `inputSchema` and `_meta` only: no `annotations`
(`readOnlyHint`, `destructiveHint`), no `title`, no `outputSchema`, and neither the contract, the plan nor a
CustomTools artifact can add them. The plan's operation list decides which tools exist, so only the
writing operations it names are exposed, but clients will not know which tool writes: the description of each tool ends with
« Read only. » or « Changes data. ». Tool names are built from the
method and path (`get_api_portal_search`); a CustomTools artifact attached to the plan lists `search_apis` in its place
(the call through it was not tried).

### 9. Which agent calls Foundry, and for whom?

The token the elicitation obtains names the person, never the agent: two agents of karim look the same to Foundry, and an
agent whose link nadia opened looks like hers. The gateway needs no change to close this. Tried on the pinned gateway,
with clients that keep a session and with stateless ones, Foundry being a recording stand-in:

- **The front asks Foundry who the agent is.** Before it passes a call on, it has Foundry check the agent's token (nginx
  `auth_request`) and adds the short answer as a header, `X-Foundry-Agent`; the gateway passes that header on. An
  agent that writes the header itself is overwritten by the front. The answer names what the issuer already writes in a token: the issuer, the
  subject and the client. No claim is asked of the identity provider.
- **The person consents on a page of Foundry.** The authorization address of the elicitation is that page, not the
  provider's. Foundry keeps the agents that called and wait for a consent, each with its person; the page shows those of the
  person signed in, their client and what they ask, then sends the browser on to the provider, which gives the
  gateway the token of the person as before. Foundry writes no authorization server.
- **Each call is checked again.** Foundry serves it when the person of the token is the person of the agent, and this
  person gave this agent the right. It reads both at each call, so that a withdrawal counts at the next one.

| Tried | Answer |
| --- | --- |
| Two agents of karim, each with its client | Each is told apart, and consented to apart |
| nadia opens the link of karim's agent | Refused on the page: no agent of hers waits |
| nadia has an agent of her own waiting, and opens the link of another person's agent | The token of nadia reaches that agent; every call it makes is refused, the persons differ |
| A right is withdrawn from one agent | Its next call is refused, the other agent goes on |
| An agent writes the header of another | Overwritten: it stays itself |

Limits:

- A stateless client shares the token of its person with their other agents (the gateway keeps it per issuer and
  subject). The first call of a second agent is therefore answered with an error, and the next one asks for the consent.
- The front must be able to ask before it passes a call on: nginx, and the ingresses that support an external
  authentication. Without it, Foundry receives no header and serves nothing to an agent.
- Both tokens must give the person the same subject. A provider that gives each client its own subject for the same
  person (« pairwise », as Entra ID does) needs its stable identifier to be read in its place. **To verify.**
- Two installations of the same client are one agent, unless each registers with the issuer.
- The agent's token reaches Foundry to be checked, never to open the API: the call itself carries the person's token.
- The chain with the provider after Foundry's page was not tried: the stand-in gave the code itself.

## Consequences

**Positive:**
- No MCP server of our own: transport, sessions, RFC 9728, audience and scope checks, URL elicitation come from reShapr.
- Rebranding is a build step tested in CI (`mcp-image` job); a new reShapr release is a digest change and a test run.
- The configuration is code in the repository, replayed at each start: the database holds nothing that cannot be rebuilt.

**Negative / trade-offs:**
- A front is required so that no « reShapr » shows; the address says `api_foundry`.
- The gateway binds the person to the agent nowhere, and uses neither PKCE nor scopes: Foundry checks the binding at each
  call (answer 9), which the front must make possible.
- No tool annotations, an English elicitation message and the suffix « MCP server » are fixed by reShapr.
- Two JVMs and a PostgreSQL for an optional component; patching jars depends on reShapr's internal layout.

**Neutral:**
- The control plane keeps reShapr's built-in organization and default gateway group; nobody outside the stack sees them.

## Proposals to reShapr

To file upstream (not done yet):

1. Settable branding: the title, the logo and the texts of the elicitation pages (a template directory or properties),
   the elicitation message, the suffix of the server name, and the `X-Reshapr-*` response headers (off or renamed).
2. Tool annotations and titles from the contract (an `x-` extension) or from CustomTools.
3. Elicitation: PKCE and the configured scopes in the authorization request; check that the person who signs in is the
   one the agent acts for (same issuer and subject, or a configurable claim); use refresh tokens.
4. Organization names with hyphens; gateway tokens hashed at rest; a configurable validity for default gateway tokens.

## Alternatives Rejected

| Alternative | Reason rejected |
| --- | --- |
| Write our own MCP server | Excluded by the PRD's decision « Serveur MCP »: the point is not to write it |
| Fork reShapr and change its sources | A fork to rebase at each release for a few templates; the jar patch is checked at build |
| Mount the templates as files | The fast-jar reads resources from its jars' index only |
| Rename by configuration | reShapr has no setting for the title, the logo or the headers |
| Expose the gateway directly | `X-Reshapr-*` headers, the icon path and the gateway's admin and version routes would be public |
| reShapr's web interface to configure | Excluded by the request; the job keeps the configuration in the repository |
