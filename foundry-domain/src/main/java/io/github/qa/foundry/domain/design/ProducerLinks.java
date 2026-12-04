package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.Comparator;
import java.util.List;
import java.util.stream.Stream;

/**
 * The links the contract does not write, from the team's dictionary or deduced
 * from the traffic (E3.4).
 */
public record ProducerLinks(List<ProducerLink> links) {
   public ProducerLinks {
      links = List.copyOf(links);
   }

   public static ProducerLinks none() {
      return new ProducerLinks(List.of());
   }

   /** These links, then those. */
   public ProducerLinks and(ProducerLinks others) {
      return new ProducerLinks(Stream.concat(links.stream(), others.links.stream()).toList());
   }

   /**
    * The links of that operation, the team's before those deduced from traffic,
    * each source in its own order.
    */
   Stream<TracedLink> of(OperationKey operation) {
      return links.stream().filter(link -> link.operation().equals(operation)).map(ProducerLink::link)
            .sorted(Comparator.comparing(TracedLink::origin));
   }
}
