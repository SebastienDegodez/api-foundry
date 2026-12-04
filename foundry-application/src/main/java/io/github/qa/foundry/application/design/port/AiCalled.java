package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.design.AiScore;
import io.github.qa.foundry.domain.shared.AiProvider;

/**
 * One AI call, as the journal keeps it (§11 Audit): the provider asked, the
 * model version that answered, the skill it was asked to apply, what it was
 * sent (the gaps' operation, path and name, never a value) and its score.
 */
public record AiCalled(AiProvider provider, String model, String skill, String input, AiScore score) {
}
