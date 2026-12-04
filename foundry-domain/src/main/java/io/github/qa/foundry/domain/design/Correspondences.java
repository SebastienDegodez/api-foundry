package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.stream.Stream;

/** The names that bind flows to one API, in the order of their rules. */
public final class Correspondences {
   private final List<Correspondence> values;

   public Correspondences(List<Correspondence> values) {
      this.values = List.copyOf(values);
   }

   public Stream<Correspondence> stream() {
      return values.stream();
   }

   /** Whether one of them binds that flow by that rule. */
   boolean bind(BindingRule rule, FlowName flow) {
      return values.stream().anyMatch(correspondence -> correspondence.binds(rule, flow));
   }

   @Override
   public boolean equals(Object other) {
      return other instanceof Correspondences same && values.equals(same.values);
   }

   @Override
   public int hashCode() {
      return values.hashCode();
   }
}
