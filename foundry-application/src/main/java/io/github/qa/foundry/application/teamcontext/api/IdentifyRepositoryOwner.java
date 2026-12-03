package io.github.qa.foundry.application.teamcontext.api;

import io.github.qa.foundry.domain.shared.RepositoryName;
import java.util.Optional;

/**
 * Query of Team context's open host service: which team space owns this
 * repository, the one an API is imported from (API ownership rule, E5.6)? No
 * repository at all gives a common API.
 */
public record IdentifyRepositoryOwner(Optional<RepositoryName> repository) {
}
