package io.github.qa.foundry.infrastructure.microcks;

/**
 * The read-only service account Foundry reads Microcks with: a Keycloak client
 * of Microcks' realm, used with the client-credentials grant when Keycloak
 * protects Microcks. The secret is empty for a Microcks without Keycloak.
 */
public record MicrocksServiceAccount(String clientId, String clientSecret) {
}
