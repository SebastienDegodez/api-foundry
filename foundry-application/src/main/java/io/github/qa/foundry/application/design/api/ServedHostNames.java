package io.github.qa.foundry.application.design.api;

import java.util.List;

/**
 * Published language: the hosts the contracts of a team space are served at, as
 * plain text, lower-case, sorted, without duplicates (E2.17).
 */
public record ServedHostNames(List<String> hosts) {
   public ServedHostNames {
      hosts = List.copyOf(hosts);
   }
}
