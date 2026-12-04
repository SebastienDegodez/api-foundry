package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.AiProvider;

/** An AI engine the instance enables: its provider and its model (E4.5). */
public record EnabledEngine(AiProvider provider, String model) {
}
