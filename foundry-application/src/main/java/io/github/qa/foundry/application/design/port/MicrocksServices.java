package io.github.qa.foundry.application.design.port;

import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.util.Optional;

/**
 * Gateway: « Which Microcks service is this API, and where does Microcks launch
 * its tests? » (E2.10). Reads only: Foundry never triggers Microcks (principles
 * 5 and 7). Empty when Microcks holds no such REST API; refuses with
 * {@link MicrocksUnavailable} when Microcks does not answer.
 */
@FunctionalInterface
public interface MicrocksServices {
   Optional<MicrocksService> serviceOf(ApiIdentity api);
}
