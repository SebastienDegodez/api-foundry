package io.github.qa.foundry.application.design.api;

import java.util.List;
import java.util.Map;

/**
 * Published language: the hosts the contracts of a team space are served at, as
 * plain text, lower-case, sorted, without duplicates, and the sources that did
 * not answer ({@value TeamContract#MICROCKS}, {@value TeamContract#GIT}), and,
 * for each host, the query parameters the contracts served at it declare as API
 * keys, lower-case, sorted, without duplicates (E2.17).
 */
public record ServedHostNames(List<String> hosts, List<String> unreached, Map<String, List<String>> queryKeys) {
   public ServedHostNames {
      hosts = List.copyOf(hosts);
      unreached = List.copyOf(unreached);
      queryKeys = Map.copyOf(queryKeys);
   }
}
