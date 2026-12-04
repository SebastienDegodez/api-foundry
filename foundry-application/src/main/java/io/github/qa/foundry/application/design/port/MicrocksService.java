package io.github.qa.foundry.application.design.port;

import java.net.URI;

/**
 * One service Microcks holds: the identifier Microcks gives it and the address
 * of Microcks' test launcher for it (E2.10).
 */
public record MicrocksService(String identifier, URI testLauncher) {
}
