package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.AiProvider;
import java.util.Optional;

/**
 * Published read model: the AI provider a team space chose, none when it allows
 * no AI (E4.5, AI disabled by default).
 */
public record AiChoice(Optional<AiProvider> provider) {
}
