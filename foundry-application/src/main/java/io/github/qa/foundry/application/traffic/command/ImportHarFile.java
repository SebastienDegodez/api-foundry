package io.github.qa.foundry.application.traffic.command;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.io.InputStream;

/**
 * Command: import a HAR file a person of the team space dropped, as traffic of
 * that team space (E2.17); the file a stream the entry point bounds.
 */
public record ImportHarFile(TeamSpaceId teamSpaceId, InputStream file) {
}
