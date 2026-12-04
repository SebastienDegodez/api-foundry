package io.github.qa.foundry.domain.design;

/** A divergence by its identity: where it is and the rule that found it. */
public record DivergenceKey(DivergencePlace place, DivergenceRule rule) {
   static DivergenceKey of(String part, DivergenceLocation location, FieldPath path, DivergenceRule rule) {
      return new DivergenceKey(new DivergencePlace(part, new DivergenceField(location, path)), rule);
   }

   /** A divergence of a parameter, a header or a status, named in one word. */
   static DivergenceKey named(String part, DivergenceLocation location, String name, DivergenceRule rule) {
      return of(part, location, name.isEmpty() ? FieldPath.root() : FieldPath.of(name), rule);
   }
}
