package io.github.qa.foundry.application.design.port;

/**
 * How an enabled AI engine is reached, as the administrator reads it: its
 * endpoint (an executable, a base URL) and where its secret comes from (an
 * environment variable, a key file), never the secret itself (E4.5).
 */
public record EngineConnection(String endpoint, String credential) {
}
