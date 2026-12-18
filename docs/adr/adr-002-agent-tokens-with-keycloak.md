---
adr: 2
title: Agent tokens issued by Keycloak, clients authenticated by private_key_jwt
status: Proposed
chosen: Keycloak as the issuer of agent tokens; private_key_jwt for every confidential client; the BFF on Microsoft's ASP.NET Core authentication packages; a real Keycloak in the tests
decision: >
  We will let Keycloak issue the agent tokens: a JWT signed RSA, for the public address of API Foundry MCP, with the
  scope api_foundry.catalogue and the claims foundry_space and foundry_permissions added by protocol mappers. Every
  confidential client (Foundry's BFF, Foundry's Microcks client, the MCP gateway) authenticates to Keycloak with
  private_key_jwt, never a shared secret. Foundry's BFF is built on Microsoft's OpenID Connect and cookie handlers, not
  on a library of our own. The tests talk to a real Keycloak started by Testcontainers; no token server is written by hand.
supersedes: null
date: 2026-12-18
ratified_by: null
---

# ADR-002: Agent tokens issued by Keycloak, clients authenticated by private_key_jwt

**Status:** Proposed
**Date:** 2026-12-18

## Context

The spike #694 first tried an authorization server inside Foundry's process (OpenIddict), as the decision « Jetons
d'agent » of `docs/PRD-access.md` (A6.5 to A6.11) describes. It worked, but at a cost: four stores of our own on the
state storage (about 400 lines against an interface of 145 members), Client ID Metadata Documents, the loopback port
rule and the SSRF safeguards written on its extension points, and a token server written by hand in the tests.

On 2026-12-18 the product owner chose a proven identity server instead, Keycloak, which the tests and the compose sample
already run, and asked for three things: no token issuing written by hand (tests included), `private_key_jwt` for client
authentication, and Microsoft's packages for the BFF instead of the library planned in #464.

This departs from the PRD's « inside Foundry's process »: the PRD is not changed here, the gap is recorded below.

## Decision

### Keycloak issues the agent tokens

- One realm for Foundry (the tests use `foundry`, `tests/Resources/keycloak/foundry-realm.json`).
- The access token is a JWS signed RS256 (header `typ` `JWT`, Keycloak's default), its keys published by the realm's
  JWKS, which is what ADR-001's gateway checks.
- Its `aud` is the public address of API Foundry MCP, added by an audience protocol mapper on a client scope
  `api_foundry.catalogue`. Keycloak also offers RFC 8707 resource indicators, but only behind the experimental feature
  `resource-indicators`. We use the mapper and keep the feature as an option.
- `foundry_space` and `foundry_permissions` (space-separated, like `scope`) are claims added by protocol mappers. Where
  they come from (user attributes, groups, or a mapper that asks Foundry) is decided in A6.5. Foundry stays the judge of
  a person's current rights: the agent token never reaches the Foundry API (A6.7), which checks its own token at every
  call (PRD-access rule 5).

### private_key_jwt for every confidential client

Foundry's BFF, Foundry's Microcks client (also its service account), and the MCP gateway when it obtains a token for
the elicitation authenticate with a client assertion (RFC 7523, `client_assertion_type`
`urn:ietf:params:oauth:client-assertion-type:jwt-bearer`). The assertion is signed with the client's private key; Keycloak
holds only the public key (a registered key or a JWKS URL). No client secret is stored anywhere. The private keys come
from a Kubernetes Secret; rotation is publishing the new key next to the old one, then removing the old one.

MCP clients such as Claude Code stay public clients (PKCE, no secret): they cannot hold a key of ours.

### The BFF on Microsoft's packages

Microsoft publishes no package named BFF. The pattern Microsoft documents for ASP.NET Core is built from:

- `Microsoft.AspNetCore.Authentication.OpenIdConnect`: the authorization code flow with PKCE against Keycloak. The client
  assertion is set on the token request in `OnAuthorizationCodeReceived` (and on refresh).
- `Microsoft.AspNetCore.Authentication.Cookies`: the session cookie of the standalone web UI.
- `Microsoft.IdentityModel.*` (already used): JWT signing and validation.

The library of our own planned by #464 (Foundry.Bff) is dropped; #464 keeps its stories (cookie, CSRF, bearer refused
from a browser), built on these handlers. Native AOT compatibility of the OpenID Connect handler is **to verify** with
`scripts/aot-check.sh` when #464 starts.

### Tests use a real Keycloak

The integration tests start Keycloak with Testcontainers (`SharedInfrastructure`) and import the test realms. The proof of
this spike, `AgentTokenKeycloakTest`, has a client of the `foundry` realm authenticate with `private_key_jwt` and receive
a token with the MCP audience, the scope and the two claims, validated with `Microsoft.IdentityModel` against the realm's
JWKS.

## Open points

- **Client ID Metadata Documents (CIMD).** Keycloak supports them only behind the experimental feature `cimd`
  (`--features=cimd`, draft of the IETF OAuth working group), with a warning that it may break in a later release. Its
  documentation also lists dynamic client registration (RFC 7591) as supported and full MCP conformance as experimental
  for the recent protocol revisions. Claude Code sends a CIMD URL as `client_id`. **To verify:** a real Claude Code
  connected to Keycloak, with `cimd` on, then with dynamic registration if CIMD fails. Open dynamic registration also
  needs a client registration policy (trusted hosts, allowed redirect URIs).
- **Consent per space.** Keycloak's consent screen grants scopes, not « one space and its permissions ». Choosing the
  space and the permissions per agent (A6.6) needs either a Keycloak extension (required action or authenticator) or a
  Foundry page in the sign-in flow. To decide in A6.5.
- **« Agents connectés » (A6.10).** The list and the revocation come from Keycloak's sessions and consents (admin REST
  API) instead of Foundry's tables. To verify in A6.10.
- **Refresh within the person's current rights.** A role removed in Foundry reaches the agent token at the next refresh
  only if the mapper reads Foundry's rights then. Short access tokens (ten minutes) bound the gap.

## Consequences

**Positive:**
- No authorization server, stores or token server of our own, in production or in the tests.
- No shared secrets: one key pair per confidential client.
- Keycloak already runs in the tests and the compose sample (ADR-001's stand-in becomes the real issuer).

**Negative / trade-offs:**
- One more service to run and upgrade next to Foundry, outside its Native AOT image.
- CIMD and resource indicators are experimental in Keycloak.
- Space and permission claims live in Keycloak's configuration (mappers), further from Foundry's rules.

**Neutral:**
- Organizations that already run Keycloak can point Foundry at their own realm.

## Alternatives Rejected

| Alternative | Reason rejected |
| --- | --- |
| OpenIddict inside Foundry.Api (first version of this spike) | Four stores of our own, CIMD and its safeguards written on extension points, a token server written by hand in the tests |
| Duende IdentityServer | A server to host ourselves, under a commercial licence beyond a revenue threshold |
| The Keycloak shipped with Microcks | The same product with less control: its realm belongs to Microcks |
| A client secret for confidential clients | A shared secret to store and rotate; `private_key_jwt` keeps the private key on the client's side only |
| A BFF library of our own (#464 as planned) | Microsoft's OpenID Connect and cookie handlers do the protocol work |
