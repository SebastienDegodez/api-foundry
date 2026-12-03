package io.github.qa.foundry.domain.traffic;

import java.util.List;
import java.util.stream.Stream;

/**
 * The names of the span attributes that may carry one value, in the order they
 * are read: the OpenTelemetry name first, then the aliases a team configured
 * ({@code http.response.body.content}, then {@code response_body}) (E2.2).
 */
public final class AttributeNames {
   private final List<String> names;

   public AttributeNames(List<String> names) {
      this.names = List.copyOf(names);
   }

   /** The OpenTelemetry name, followed by the aliases not already named. */
   static AttributeNames of(String standard, List<String> aliases) {
      return new AttributeNames(Stream.concat(Stream.of(standard), aliases.stream().map(String::strip))
            .filter(name -> !name.isEmpty()).distinct().toList());
   }

   public List<String> names() {
      return names;
   }

   Stream<String> stream() {
      return names.stream();
   }

   @Override
   public boolean equals(Object other) {
      return other instanceof AttributeNames same && names.equals(same.names);
   }

   @Override
   public int hashCode() {
      return names.hashCode();
   }
}
