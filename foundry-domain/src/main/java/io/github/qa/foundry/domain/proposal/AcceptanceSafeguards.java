package io.github.qa.foundry.domain.proposal;

import java.util.function.BooleanSupplier;
import java.util.function.Consumer;

/**
 * What an automatic acceptance waits on (E4.3, E1.10, PRD §11 Audit): the
 * checks finding the proposal deliverable, read under the proposal's lock, and
 * the journal keeping each acceptance before its item changes.
 */
public record AcceptanceSafeguards(BooleanSupplier deliverable, Consumer<ProposalItemDecided> journal) {
}
