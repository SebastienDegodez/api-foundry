package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.application.teamcontext.api.AuditRuleChoices;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Optional;

/**
 * Reads the {@code .foundry/rules/audit.yaml} of one team space (E1.18, PRD
 * §10): none when the team has no such file; refuses with
 * {@code AuditRulesNotReadable} a file of another shape.
 */
public interface TeamAuditRules {
   Optional<AuditRuleChoices> read(TeamSpaceId teamSpaceId);
}
