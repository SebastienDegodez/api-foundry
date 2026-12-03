package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.SourceKind;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * The part each audited contract plays among the sources of its API (E2.4; PRD
 * glossary « Source primaire / secondaire »), by the name of the API whatever
 * its version: when the API is both in Microcks and in the team's git
 * repository, the repository is its primary source, the one Foundry changes
 * through a pull request, and the Microcks copy its secondary, only compared; a
 * copy in Microcks alone is its own primary source; a contract of the
 * repository without a copy in Microcks is primary and says so. A file the CLI
 * was given is never a primary source and plays no part. PO default: until
 * {@code .foundry/config.yaml} names the primary source, it is the team's
 * repository.
 */
final class SourceRoles {
   static final String PRIMARY = "primary";
   static final String SECONDARY = "secondary";
   static final String NO_MICROCKS_COPY = "no-microcks-copy";
   static final String NONE = "";

   private final Map<SourceKind, Set<String>> apisBySource;

   private SourceRoles(Map<SourceKind, Set<String>> apisBySource) {
      this.apisBySource = apisBySource;
   }

   static SourceRoles of(List<ContractAudited> audits) {
      return new SourceRoles(audits.stream().collect(Collectors.groupingBy(ContractAudited::source,
            Collectors.mapping(SourceRoles::apiName, Collectors.toSet()))));
   }

   /** {@code primary}, {@code secondary}, {@code no-microcks-copy}, or none. */
   String of(ContractAudited audited) {
      return switch (audited.source()) {
         case MICROCKS -> holds(SourceKind.GIT, audited) ? SECONDARY : PRIMARY;
         case GIT -> holds(SourceKind.MICROCKS, audited) ? PRIMARY : NO_MICROCKS_COPY;
         case FILE -> NONE;
      };
   }

   private boolean holds(SourceKind source, ContractAudited audited) {
      return apisBySource.getOrDefault(source, Set.of()).contains(apiName(audited));
   }

   private static String apiName(ContractAudited audited) {
      return audited.audit().contract().api().name().value();
   }
}
