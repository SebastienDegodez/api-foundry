package io.github.qa.foundry.domain.design;

/**
 * Where a propagated value comes from, the expression the step writes
 * ({@code $steps.createOrder.outputs.orderId}), and the value the earlier
 * step's example answers there ({@code ORD-104233}).
 */
public record PropagatedSource(String expression, String value) {
}
