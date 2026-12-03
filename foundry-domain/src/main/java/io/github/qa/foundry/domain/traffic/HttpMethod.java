package io.github.qa.foundry.domain.traffic;

/** The method of an observed request: {@code GET}, {@code POST}… */
public record HttpMethod(String value) {
}
