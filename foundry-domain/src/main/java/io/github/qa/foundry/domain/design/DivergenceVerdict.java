package io.github.qa.foundry.domain.design;

/** The choice a person made on one divergence (E2.10). */
public record DivergenceVerdict(DivergenceSubject subject, DivergenceChoice choice) {
}
