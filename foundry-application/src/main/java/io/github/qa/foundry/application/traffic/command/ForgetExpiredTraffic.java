package io.github.qa.foundry.application.traffic.command;

/**
 * Command: forget, in every team space, the traffic its retention no longer
 * keeps, even when no export arrives to do it (§11 Données, H3).
 */
public record ForgetExpiredTraffic() {
}
