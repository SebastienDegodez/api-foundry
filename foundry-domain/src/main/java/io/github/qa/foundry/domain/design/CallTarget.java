package io.github.qa.foundry.domain.design;

/**
 * What an observed call names: its method and its concrete path
 * ({@code GET /pastry/Millefeuille}) (E2.3).
 */
public record CallTarget(String method, String path) {
}
