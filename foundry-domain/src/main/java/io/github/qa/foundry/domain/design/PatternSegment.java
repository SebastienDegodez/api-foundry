package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** One segment of a {@link PathPattern}: fixed, or a named parameter (E2.8). */
public sealed interface PatternSegment permits FixedSegment, NamedSegment {
   /** As written in the pattern: {@code orders}, {@code {orderId}}. */
   String text();

   /** Whether one segment of an observed path fits it. */
   boolean fits(PathSegment segment);

   /** The parameter it names, if it names one. */
   Optional<NamedSegment> named();

   /**
    * Whether it may stand, in a person's correction, where the proposed segment
    * stood: a fixed segment unchanged, a parameter renamed, or a parameter written
    * as the fixed segment it is (E2.12).
    */
   boolean corrects(PatternSegment proposed);
}
