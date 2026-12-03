package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.teamcontext.RepositoryOwners;

/**
 * Gateway: « Which team space did the administrator bind each repository to? »
 * Every binding of the instance at once, a setting per forge
 * ({@code foundry.github.team-bindings},
 * {@code foundry.azure-devops.team-bindings}), to tell the owner of an API (API
 * ownership rule, E5.6, §11 Isolation); none when the setting names none.
 */
@FunctionalInterface
public interface InstanceBindings {
   RepositoryOwners owners();
}
