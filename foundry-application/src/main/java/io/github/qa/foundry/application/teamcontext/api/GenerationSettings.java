package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.ExamplesMode;
import io.github.qa.foundry.domain.shared.Seed;

/**
 * Published read model: the seed a generation draws from, its examples mode and
 * the language of the team space ({@code fr}, {@code en}).
 */
public record GenerationSettings(Seed seed, ExamplesMode examples, String language) {
}
