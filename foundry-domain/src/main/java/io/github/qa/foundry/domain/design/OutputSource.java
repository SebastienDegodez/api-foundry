package io.github.qa.foundry.domain.design;

/** The step whose response gives an output, and the origin of its link. */
public record OutputSource(StepId step, LinkSource origin) {
}
