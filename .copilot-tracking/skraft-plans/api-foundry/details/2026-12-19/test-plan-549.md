<!-- markdownlint-disable-file -->
# Test plan: the agent reads the context of its own team (#549)

## Scenarios

| # | Scenario | Component | Tags |
|---|---|---|---|
| S1 | L'agent connecté par Karim pour checkout-team lit le dictionnaire, la règle, la mémoire et le skill de checkout-team | foundry | @AC-01 @walking-skeleton @happy-path |
| S2 | L'agent de Karim, membre de checkout-team et de loyalty et administrateur, ne peut lire que le contexte de checkout-team | foundry | @AC-02 @happy-path |
| S3 | Le contexte de payments-team répond à l'agent de Karim comme celui de l'équipe inexistante « equipe-fantome » | foundry | @AC-04 @error-case |
| S4 | Aucune réponse à l'agent de Karim ne contient la règle « remboursement plafonné à 5 000 € » de payments-team | foundry | @AC-05 @error-case |
| S5 | La page « Pour les agents » montre à Karim, de checkout-team et de loyalty, le seul contexte de checkout-team | foundry | @AC-03 @happy-path |

## Coverage matrix

| Scenario | Use Case Boundary | Layer | Double Type | Extraction Reason | Priority |
|---|---|---|---|---|---|
| Walking skeleton of S1 | ReadTeamContext | Entry point | API Foundry MCP as delivered (image, control plane, configuration job, front), Keycloak (Testcontainers), Foundry API in process, team folders of tests/Resources/team-context | — | P1 |
| S1 | ReadTeamContext | Application | file-system team folders of tests/Resources/team-context | — | P1 |
| S2 | ReadTeamContext | Application | same; MCP integration test with Karim in loyalty and foundry-admins | — | P1 |
| S3 | ReadTeamContext | Application | same; MCP integration test | — | P1 |
| S4 | ReadTeamContext | Application | same; MCP integration test over every declared tool, every Markdown and every GET page | — | P1 |
| S5 | GET /api/portal/agents | Entry point | in-process host (AgentConnectionApiTest), Vitest (agents.test.ts), Playwright on the Microcks mock (agents.spec.ts) | — | P1 |
| AgentConsent — consent bounded by membership | ReadTeamContext | Domain | none | branch_unreachable_via_AC (a consented space the person left) | P2 |
| Credentials flag of a dictionary | ReadTeamContext | Domain | none | branch_unreachable_via_AC (existing rule: flagged, never refused) | P2 |
