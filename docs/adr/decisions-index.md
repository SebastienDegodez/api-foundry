# Decisions index

One row per architecture decision record of `docs/adr/`.

| ADR | Title | Status | Ratified by | Decision |
| --- | --- | --- | --- | --- |
| [001](adr-001-api-foundry-mcp-on-reshapr.md) | API Foundry MCP on the reShapr gateway | Proposed | | The reShapr gateway rebranded by image, its control plane and PostgreSQL, a configuration job, a public front |
| [002](adr-002-agent-tokens-with-keycloak.md) | Agent tokens issued by Keycloak, clients authenticated by private_key_jwt | Proposed | | Keycloak issues the agent tokens (MCP audience, scope, space and permission claims by mappers), private_key_jwt for every confidential client, the BFF on Microsoft's OpenID Connect and cookie handlers, a real Keycloak in the tests |
