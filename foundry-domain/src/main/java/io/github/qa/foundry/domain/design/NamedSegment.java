package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * A path parameter of a pattern ({@code {orderId}}): it takes any non-empty
 * segment; its name and where the name comes from (E2.8).
 */
public record NamedSegment(ParameterName name, NamingOrigin origin) implements PatternSegment {
   @Override
   public String text() {
      return "{" + name.value() + "}";
   }

   @Override
   public boolean fits(PathSegment observed) {
      return !observed.text().isEmpty();
   }

   @Override
   public Optional<NamedSegment> named() {
      return Optional.of(this);
   }

   @Override
   public boolean corrects(PatternSegment proposed) {
      return proposed.named().isPresent();
   }

   NamedSegment ranked(int rank) {
      return new NamedSegment(name.ranked(rank), origin);
   }
}
