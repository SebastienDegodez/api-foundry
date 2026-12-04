package io.github.qa.foundry.domain.design;

/** A divergence by its identity: where it is and the rule that found it. */
public record DivergenceKey(DivergencePlace place, DivergenceRule rule) {
   static DivergenceKey of(String part, DivergenceLocation location, String path, DivergenceRule rule) {
      return new DivergenceKey(new DivergencePlace(part, new DivergenceField(location, path)), rule);
   }
}
