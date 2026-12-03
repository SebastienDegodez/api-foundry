package io.github.qa.foundry.domain.traffic;

/** The request of an exchange: its line, its headers and its body. */
public record ExchangeRequest(RequestLine line, HttpMessage message) {
}
