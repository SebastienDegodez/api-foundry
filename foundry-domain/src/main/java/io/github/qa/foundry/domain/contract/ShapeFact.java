package io.github.qa.foundry.domain.contract;

/**
 * One fact a consumer of a contract relies on (E1.14): at a place, a facet.
 */
public record ShapeFact(FactPlace place, Facet facet) {
}
