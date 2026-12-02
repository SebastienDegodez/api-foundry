package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.GherkinMappings;

/**
 * Reads the {@code .foundry/mappings.yaml} of one team space: its section
 * {@code gherkin} (PRD §10, §14).
 */
public interface TeamMappings {
   GherkinMappings gherkin(TeamSpaceId teamSpaceId);
}
