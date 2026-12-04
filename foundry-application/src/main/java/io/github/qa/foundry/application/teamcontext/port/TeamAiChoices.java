package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.AiProvider;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.Optional;

/**
 * Reads which AI provider a team space chose in its
 * {@code .foundry/config.yaml} (key {@code ai}, E4.5); none when it allows no
 * AI.
 */
public interface TeamAiChoices {
   Optional<AiProvider> aiProviderOf(TeamSpaceId teamSpaceId);
}
