package io.github.qa.foundry.domain.design;

/**
 * What a call answered that a link is deduced from (E3.4): its {@code Location}
 * header and its response body, as observed.
 */
public record LocatedAnswer(String location, String body) {
}
