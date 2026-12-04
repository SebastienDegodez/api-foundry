package io.github.qa.foundry.domain.design;

import java.util.Optional;

/** A segment of a pattern that a path holds as is ({@code orders}). */
public record FixedSegment(PathSegment segment) implements PatternSegment {
   @Override
   public String text() {
      return segment.text();
   }

   @Override
   public boolean fits(PathSegment observed) {
      return segment.equals(observed);
   }

   @Override
   public Optional<NamedSegment> named() {
      return Optional.empty();
   }

   @Override
   public boolean corrects(PatternSegment proposed) {
      return proposed.named().isPresent() || proposed.text().equals(text());
   }
}
