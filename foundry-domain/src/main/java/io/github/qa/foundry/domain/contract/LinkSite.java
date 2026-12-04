package io.github.qa.foundry.domain.contract;

import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * The response a link joins: its operation, as the contract writes it
 * ({@code POST /orders}), and its status ({@code 201}).
 */
public record LinkSite(OperationKey operation, String status) {
}
