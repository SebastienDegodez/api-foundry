---
adr: 2
title: Agent tokens issued by OpenIddict in Foundry's process
status: Proposed
chosen: OpenIddict server in Foundry.Api, stores of Foundry's own on the state storage, Client ID Metadata Documents resolved by the application store
decision: >
  We will issue agent tokens with OpenIddict's server, inside Foundry.Api and in Native AOT, with four stores written on
  Foundry's state storage instead of EF Core. MCP clients name themselves by a Client ID Metadata Document, which the
  application store resolves. The person signs in through Foundry.Bff and consents on a Foundry page; the access token is a
  JWS signed RSA, for the MCP server's address, with the agent scope, one space and the chosen permissions.
supersedes: null
date: 2026-12-18
ratified_by: null
---

# ADR-002: Agent tokens issued by OpenIddict in Foundry's process

**Status:** Proposed
**Date:** 2026-12-18

## Context

`docs/PRD-access.md` (A6.5 to A6.11, decision « Jetons d'agent ») wants Foundry to issue the tokens of the agents itself,
with a proven authorization server inside its process, never written by hand, the identity provider serving only the
person's sign-in. The candidate is OpenIddict (Apache 2.0), marked trimming and Native AOT compatible; its EF Core store is
not usable in Native AOT and the repository has no EF Core. ADR-001 (API Foundry MCP on reShapr) says what the gateway
expects: JWTs not encrypted, signed RSA, `aud` the server's address, the required scope, a JWKS it can reach, and an
authorization server a real Claude Code can register with. The spike #694 answers six questions before A6 is cut.

What follows was observed on the release pinned in `Directory.Packages.props` (the latest stable one), by running the check
`OpenIddict agent tokens` of `tests/Foundry.AotCheck` (code under `tests/Foundry.AotCheck/AgentTokens/`), with the JIT and as
a native linux-x64 binary published by `scripts/aot-check.sh`, and by reading the packages' assemblies and documentation.

## Decision

We will add OpenIddict's server (ASP.NET Core integration) to Foundry.Api, with the authorization code flow, PKCE S256 only,
refresh tokens, and the authorization and token endpoints in passthrough so that Foundry's code decides the consent and
every refresh. Its four stores are Foundry's own, on the state storage. The access tokens are JWS signed RSA, not encrypted,
published by `/.well-known/jwks`; codes and refresh tokens stay encrypted with Foundry's own key. MCP clients are resolved
from their Client ID Metadata Document by the application store; a derived application manager accepts any loopback port.

## Answers

### 1. Does it compile in Native AOT, server and validation, without a suppressed warning?

Yes. `OpenIddict.Core`, `OpenIddict.Server.AspNetCore`, `OpenIddict.Validation.AspNetCore` and
`OpenIddict.Validation.SystemNetHttp` are referenced by `tests/Foundry.AotCheck` (the old `spikes/AotDependencies` became
this project). `scripts/aot-check.sh` publishes it for linux-x64 with trimming and AOT warnings as errors: no IL2xxx or
IL3xxx warning, and the project suppresses none (its `NoWarn` holds CA1303, CA1848 and CA2007 only). The native binary
then runs the whole flow below, and passes. The assemblies carry `IsAotCompatible` and `IsTrimmable`.

Two traps found on the way, neither from OpenIddict: a minimal API handler written `async (HttpContext http) => await
Handler(http)` binds as a `RequestDelegate` and silently drops the returned `IResult` (an empty 200); and `dotnet format
--verify-no-changes` reports IL2026 and IL3050 on every `MapGet` because it does not run the request delegate generator
(the build does; known for `Foundry.Api` already).

### 2. What do stores on the state storage take?

The four store interfaces have 145 members (applications 42, authorizations 32, scopes 28, tokens 43); with an entity class
each and a dictionary, they are about 400 lines (`AgentTokenStores.cs`), mostly one-line getters and setters. What the flows
of the check use, and what the real stores must do:

| Store | Kept | Notes |
| --- | --- | --- |
| Applications | The clients of the configuration; MCP clients are resolved from their document, cached, never stored | Its id is the `client_id` for a CIMD client, so authorizations and tokens find it again |
| Authorizations | One per connected agent: subject, client, scopes, status, type, creation date | « Agents connectés » (A6.10) lists and revokes them; to add: the space, permissions and end of the consent in its properties |
| Tokens | Authorization codes and refresh tokens: id, authorization, status, dates, subject, type | Access tokens are JWS, not stored. Redemption must be atomic: an optimistic concurrency token (`UPDATE … WHERE concurrency_token = @old`), which the dictionary of the check does not need |
| Scopes | None | Scopes are fixed by `RegisterScopes`; the store finds nothing and refuses to write |

The members taking an `IQueryable` delegate (`CountAsync`, `GetAsync`, `ListAsync` with a query) cannot be translated by
files or Dapper; the check's stores throw `NotSupportedException` and no flow called them. In Foundry they become dedicated
queries of `IStateDatabase` (SQLite or PostgreSQL with Dapper.AOT): three tables (`agent_authorizations`, `agent_tokens`,
and `agent_applications` for the configured clients only), their schema applied by the chart like the other tables, plus a
prune job (`PruneAsync`: expired and revoked rows). On files, the single use of a refresh token across replicas needs a
lock the shared directory does not give: agent tokens need SQLite (one replica) or PostgreSQL. **To verify:** the stores on
`IStateDatabase` and the concurrency under two replicas.

The signing key (RSA) and the encryption key come from a Kubernetes Secret, shared by every replica; the check makes them at
start. OpenIddict publishes every signing key in the JWKS and signs with the first: rotation is adding a key first, then
removing the old one after the longest access token lifetime.

### 3. Does it live with Foundry.Bff: sign-in at the identity provider, then consent on a Foundry page?

Yes, as far as an ASP.NET Core session goes. In the check, a cookie scheme stands in for Foundry.Bff's session (#464 is
not built yet) and is the default scheme; OpenIddict's server and validation register their own schemes and take none of
the default. The authorization endpoint is in passthrough:

1. No session: Foundry challenges the session scheme, the person is sent to the sign-in (`/bff/login`, with the
   authorization request as return address). Proven with a redirect; the identity provider itself is #464's.
2. A session: Foundry redirects to its consent page with the request; the page offers only the spaces where the person has
   a role, with their current permissions there (`payments: generate read`).
3. The page posts the request back with `foundry_space`, `foundry_permissions` and `foundry_duration`; more than the
   person's current rights, or a duration beyond the maximum (ninety days), returns `access_denied` to the client.
4. Otherwise Foundry creates a permanent authorization and signs the person in to OpenIddict, which sends the code.

**To build** with #464 and A6.5: the consent page in the web UI must submit a real form (the response is a redirect to the
client), protected against cross-site requests like the other Bff posts; the identity provider's sign-in returns to the
authorization endpoint.

### 4. Client ID Metadata Documents: do MCP clients use them, does OpenIddict accept them?

MCP clients do: the MCP specification recommends them, and Claude Code publishes its own at
`https://claude.ai/oauth/claude-code-client-metadata` and uses that URL as `client_id` (read on 2026-12-18: public client,
`token_endpoint_auth_method` `none`, `application_type` `native`, redirect URIs `http://localhost/callback` and
`http://127.0.0.1/callback` without a port). Claude Code also does dynamic registration and pre-registered client ids (zuplo's MCP client compatibility table).

OpenIddict does not, natively: no `client_id_metadata_document_supported` nor `registration_endpoint` in the stable package
nor in the preview of the next major release (their assemblies were searched); openiddict-core issues 2552 (« Implement
CIMD ») and 2404 (dynamic client registration) are open. The check adds it with three extension points, without touching
the protocol:

- A discovery handler announces `client_id_metadata_document_supported: true`, in `/.well-known/oauth-authorization-server`
  (RFC 8414, which MCP clients read first) and `/.well-known/openid-configuration`.
- The application store resolves an `https` `client_id` by fetching its document (no redirect, five seconds, five KiB,
  cache bounded to an hour) and refuses it unless the document names that very URL, declares a public client and lists
  redirect URIs. The application it builds may do the code flow with PKCE, refresh, the agent scope and the MCP resource
  only. An impostor's document is refused with 400 and no redirect.
- A derived application manager accepts any port on a loopback redirect URI of the document (RFC 8252, 7.3):
  OpenIddict compares exactly, so `http://localhost:3118/callback` against Claude Code's portless URIs is refused otherwise
  (the same mismatch broke Claude Code against some servers, anthropics/claude-code issue 37747). A different path stays
  refused.

Fetching a URL given by the client is a server-side request: Foundry must also refuse private address ranges and share the
cache between replicas, which the check does not do. **To verify:** the connection of a real Claude Code to Foundry, behind TLS; without CIMD it
would fall back on dynamic registration, which we would then have to write on OpenIddict's application manager.

### 5. Are the tokens JWTs signed RSA, for the MCP address (RFC 8707), with the gateway's scope, published by a JWKS?

Yes, proven by the check, which validates them as reShapr's gateway does (keys from the JWKS named by discovery, the issuer,
the MCP address as audience, RS256 or PS256, no clock skew), and with OpenIddict's own validation on a stand-in resource:

- Three parts (a JWS, `DisableAccessTokenEncryption`), header `alg` RS256, `typ` `at+jwt`, `kid` present in the JWKS as an
  RSA key.
- `aud` is exactly the `resource` the client sent (`RegisterResources` and the application's `rsrc:` permission); another
  audience is refused (`SecurityTokenInvalidAudienceException`), and OpenIddict's validation answers 200 with the right
  audience, 401 without a token and 401 once expired.
- `scope` is the agent scope plus `offline_access`, which Foundry grants itself so that an agent always gets a refresh token;
  `iss`, `sub`, `client_id`, `iat`, `exp`, `jti`; OpenIddict adds `oi_au_id`, `oi_tkn_id` and `oi_prst`.
- Access tokens live at most ten minutes, never past the consent: a two-second consent gives a token refused as expired
  three seconds later (`SecurityTokenExpiredException`).

**To verify:** reShapr's gateway pointed at Foundry's issuer and JWKS (the issuer ends with `/`, compared as is), and
whether it accepts a `scope` holding `offline_access` next to its required scope.

### 6. How does the token carry the space and the permissions, never beyond the person's current rights?

Two claims, written by Foundry at the consent and at every refresh, in the access token only: `foundry_space` (one space)
and `foundry_permissions` (space-separated, as `scope`: `read`, `generate`, `propose`). The OAuth scope stays the right to
reach the MCP server: a client cannot ask for permissions, the person chooses them. The end of the consent stays in the
code and the refresh token (`foundry_consent_until`), private to Foundry. Proven by the check:

- The consent refuses what the person cannot grant now (`read propose` when they have `read generate`: `access_denied`).
- At each refresh the token endpoint (passthrough) intersects the consented permissions with the person's current rights
  and refuses the refresh when nothing remains or the consent has ended: after the person lost `generate`, the refreshed
  token says `read`.
- Refresh tokens rotate, never slide past the consent (`DisableSlidingRefreshTokenExpiration`), have no reuse leeway: a
  replayed refresh token is refused and revokes its chain (the new one is refused too).
- Disconnecting the agent (its authorization and tokens revoked) makes its refresh token refused.

So a role removed in Foundry reaches the agent token within ten minutes. A2.6 (« à la requête suivante ») holds because the
agent token never reaches the Foundry API (A6.7): the API gets its own token through the elicitation, and checks it against
the person's current rights at every call (PRD-access rule 5).

## Consequences

**Positive:**
- No authorization server of our own: codes, PKCE, rotation and replay detection, resource indicators, discovery and JWKS
  are OpenIddict's, in Foundry's process and its Native AOT image.
- The token carries what the gateway needs and what Foundry decides, nothing from the identity provider.
- OpenIddict also offers token exchange (RFC 8693): a way, later, for a gateway to obtain a Foundry API token bound to the
  agent's person, which would close ADR-001's elicitation gap. Not tried; reShapr does not exchange tokens.

**Negative / trade-offs:**
- Four stores to write and maintain on the state storage, against an interface that changes with OpenIddict's major
  releases; the IQueryable members stay unsupported.
- CIMD, the loopback port rule and the SSRF safeguards are our code on OpenIddict's extension points, until openiddict-core
  issue 2552 lands.
- Agent tokens need SQLite or PostgreSQL, not the files storage alone, once there is more than one replica.

**Neutral:**
- The identity provider keeps the person's sign-in only; Foundry.Bff (#464) comes before A6.5.

## For #548 (search_apis for agents)

- #548 can start on the sample's Keycloak stand-in (ADR-001): the token shape is the same. Switching to Foundry is a change
  of the plan's `authorizationServers`, `jwksUri` and `scopes` (`api_foundry.catalogue` in the check) in
  `samples/docker-compose/mcp/api-foundry-mcp.json`, and of the elicitation's OAuth client toward Foundry's endpoints.
- Before a real Claude Code connects: Foundry.Bff's session (#464), the stores on `IStateDatabase`, the keys from a Secret,
  the consent page, all in the A6 slices.

## Alternatives Rejected

| Alternative | Reason rejected |
| --- | --- |
| Write the authorization server by hand | Excluded by the PRD's decision « Jetons d'agent » |
| OpenIddict's EF Core stores | EF Core is not usable in Native AOT and the repository has none |
| Degraded mode (no stores) | No authorization to revoke, no single-use refresh token, no « Agents connectés » |
| A separate identity server (Keycloak, an external service) | One more service to run; the PRD wants it inside Foundry's process |
| Permissions as OAuth scopes | The client would choose them; the person chooses them at the consent, per space |
| Dynamic client registration first | Not native in OpenIddict either; CIMD is what the MCP specification recommends and Claude Code sends |
