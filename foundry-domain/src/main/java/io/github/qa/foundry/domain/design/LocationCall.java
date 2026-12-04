package io.github.qa.foundry.domain.design;

/**
 * An observed {@code 2xx} call whose response carries a {@code Location} header
 * (E3.4): what it called and what it answered.
 */
public record LocationCall(CallTarget call, LocatedAnswer answer) {
}
