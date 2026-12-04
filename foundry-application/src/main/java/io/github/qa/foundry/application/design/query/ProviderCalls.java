package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.domain.shared.AiProvider;

/** How many times a provider was called over the period. */
public record ProviderCalls(AiProvider provider, long calls) {
}
