package io.github.qa.foundry.domain.design;

/**
 * A parameter a link gives a value to, as written ({@code orderId} or
 * {@code path.orderId}), and its runtime expression
 * ({@code $response.body#/id}).
 */
public record LinkParameter(String name, String expression) {
}
