package io.github.qa.foundry.domain.design;

/** A link and where it comes from (E3.4). */
public record TracedLink(ContractLink link, LinkSource origin) {
}
