package io.github.qa.foundry.application.traffic.port;

import java.util.List;

/**
 * A source of the team space's contracts did not answer (Microcks, the team's
 * repository), so the hosts in the scope of a HAR import are not known (E2.17,
 * §11 Innocuité): the import is refused, nothing kept, rather than ignore calls
 * a contract of that source would have taken.
 */
public final class ContractSourcesUnreachable extends RuntimeException {
   private final List<String> sources;

   public ContractSourcesUnreachable(List<String> sources) {
      super("Contract sources not answering: " + sources, null, false, false);
      this.sources = List.copyOf(sources);
   }

   public List<String> sources() {
      return sources;
   }
}
