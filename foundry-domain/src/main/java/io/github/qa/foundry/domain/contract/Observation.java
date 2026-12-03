package io.github.qa.foundry.domain.contract;

/** What a rule saw in a contract: its arguments and its places (E1.9). */
public record Observation(FindingArguments arguments, Locations locations) {
}
