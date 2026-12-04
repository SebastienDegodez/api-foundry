package io.github.qa.foundry.domain.contract;

/**
 * A link deduced from traffic, added under the {@code links} of a response of
 * the contract (E3.7, E1.15): the response it joins and the link.
 */
public record LinkAddition(LinkSite site, AddedLink link) implements ContractEdit {
}
