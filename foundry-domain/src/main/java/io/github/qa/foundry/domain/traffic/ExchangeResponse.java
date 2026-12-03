package io.github.qa.foundry.domain.traffic;

/** The response of an exchange: its status code, its headers and its body. */
public record ExchangeResponse(StatusCode status, HttpMessage message) {
}
