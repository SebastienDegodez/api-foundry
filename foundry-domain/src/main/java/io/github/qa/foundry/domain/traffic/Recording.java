package io.github.qa.foundry.domain.traffic;

import java.util.List;
import java.util.TreeSet;
import java.util.stream.Collectors;

/**
 * The calls a browser recorded in one HAR file, in their order, and the entries
 * that were no HTTP call (E2.17).
 */
public record Recording(List<RecordedCall> calls, IgnoredEntries ignored) {
   public Recording {
      calls = List.copyOf(calls);
   }

   /**
    * The credential headers its calls carry unmasked, request or response, and the
    * credential parameters of their queries (§11 Données).
    */
   public ExposedCredentials exposedCredentials() {
      return exposedCredentials(ServedHosts.named(List.of()));
   }

   /**
    * The credential headers its calls carry unmasked, request or response, and the
    * parameters of their queries that carry a credential at the host they reached
    * (§11 Données).
    */
   public ExposedCredentials exposedCredentials(ServedHosts hosts) {
      return new ExposedCredentials(
            calls.stream().flatMap(RecordedCall::exposedCredentials).collect(Collectors.toCollection(TreeSet::new)),
            calls.stream().flatMap(call -> call.exposedQueryCredentials(hosts))
                  .collect(Collectors.toCollection(TreeSet::new)));
   }

   /**
    * Its calls to the hosts served as exchanges, without their credential headers
    * and query parameters; the others ignored and counted with the entries that
    * were no call.
    */
   public RecordingImport within(ServedHosts hosts) {
      List<Exchange> kept = calls.stream().filter(call -> call.within(hosts))
            .map(call -> call.withoutCredentials(hosts)).toList();
      return new RecordingImport(new Exchanges(kept), ignored.plus(calls.size() - (long) kept.size()));
   }
}
