package io.github.qa.foundry.domain.contract;

/**
 * The name of a link under its response's {@code links} ({@code getOrder}) and
 * its description, which says where Foundry deduced it from.
 */
public record LinkHeading(String name, String description) {
}
