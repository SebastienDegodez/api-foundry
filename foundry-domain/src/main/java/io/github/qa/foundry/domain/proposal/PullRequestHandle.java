package io.github.qa.foundry.domain.proposal;

import java.net.URI;

/**
 * How a pull request Foundry opened is reached (E1.5, E4.3): its address, and
 * the number and head commit that pin it.
 */
public record PullRequestHandle(URI address, PullRequestPin pin) {
}
