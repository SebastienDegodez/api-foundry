package io.github.qa.foundry.domain.design;

/**
 * A source description an existing Arazzo document declares (E3.8): its name
 * ({@code order-api}) and its {@code url} as written, never fetched.
 */
public record WrittenSource(String name, String url) {
}
