package io.github.qa.foundry.domain.traffic;

/** One HTTP call: its request and the response the service gave (E2.7). */
public record HttpCall(ExchangeRequest request, ExchangeResponse response) {
}
