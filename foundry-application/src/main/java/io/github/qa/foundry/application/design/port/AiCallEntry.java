package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.time.Instant;

/** An AI call kept in a team space's journal, with the time it was kept. */
public record AiCallEntry(TeamSpaceId teamSpaceId, Instant at, AiCalled call) {
}
