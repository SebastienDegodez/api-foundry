package io.github.qa.foundry.domain.traffic;

/** The method and the target of an observed request. */
public record RequestLine(HttpMethod method, RequestTarget target) {
}
