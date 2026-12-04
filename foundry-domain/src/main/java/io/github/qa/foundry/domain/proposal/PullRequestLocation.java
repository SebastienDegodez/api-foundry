package io.github.qa.foundry.domain.proposal;

import java.net.URI;

/**
 * Where a pull request Foundry opened lives on its forge (E1.5): its branches,
 * the base it goes onto and the head Foundry created, and its address.
 */
public record PullRequestLocation(PullRequestBranches branches, URI address) {
}
