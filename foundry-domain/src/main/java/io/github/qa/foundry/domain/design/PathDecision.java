package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** A person's decision on a proposed path pattern (E2.12). */
public sealed interface PathDecision permits PathConfirmation, PathCorrection {
   /**
    * What the decision makes of a path whose pattern is, so far, the one decided:
    * none when the decision is about another pattern or does not fit the path.
    */
   Optional<DecidedPattern> applyTo(DecidedPattern decided, ObservedPath path);

   /**
    * Whether the decision keeps this path fixed: a correction into that very path.
    */
   boolean keepsFixed(ObservedPath path);
}
