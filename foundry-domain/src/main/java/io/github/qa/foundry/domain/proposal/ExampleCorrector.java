package io.github.qa.foundry.domain.proposal;

/**
 * Writes a correction into the example of a review item (E5.1). The files are
 * text to the domain; an adapter knows their format.
 */
@FunctionalInterface
public interface ExampleCorrector {
   /**
    * The files with the value at the correction's path replaced in the example of
    * that item; every other file as it is.
    */
   ProposedFiles corrected(ProposedFiles files, ReviewItemKey key, Correction correction);
}
