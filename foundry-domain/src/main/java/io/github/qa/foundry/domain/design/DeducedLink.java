package io.github.qa.foundry.domain.design;

/**
 * A link deduced from the {@code Location} header the traffic shows, and how
 * many observed calls named its target (E3.4).
 */
public record DeducedLink(ProducerLink link, int calls) {
}
