package io.github.qa.foundry.domain.teamcontext;

import io.github.qa.foundry.domain.shared.ApiIdentity;

/**
 * One entry of the section {@code traffic} of a team's
 * {@code .foundry/mappings.yaml} (PRD §10, §14): the service whose flow it
 * binds, as written, and the API, by its name and version, it binds it to.
 */
public record TrafficMapping(String service, ApiIdentity api) {
}
