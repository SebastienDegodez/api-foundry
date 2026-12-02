package io.github.qa.foundry.domain.proposal;

import java.util.List;

/**
 * Takes the examples of rejected items out of the files a proposal delivers
 * (E1.5, E1.13): a rejected example never leaves Foundry. The files are text to
 * the domain; an adapter knows their format.
 */
@FunctionalInterface
public interface RejectionFilter {
   /** The files without the examples of these rejected items. */
   ProposedFiles withoutRejected(ProposedFiles files, List<ReviewItemKey> rejected);
}
