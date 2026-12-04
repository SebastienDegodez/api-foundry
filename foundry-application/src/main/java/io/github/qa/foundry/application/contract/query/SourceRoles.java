package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.PrimarySource;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.stream.Collectors;

/**
 * The part each audited contract plays among the sources of its API (E2.4; PRD
 * glossary « Source primaire / secondaire »), by the name and version of the
 * API: when the same API version is both in Microcks and in the team's git
 * repository, its copy in the source the team designates
 * ({@code sources.primary} of {@code .foundry/config.yaml}) is its primary
 * source, the only one Foundry proposes to change, and the other its secondary,
 * only compared; a copy in one source alone is its own primary source, whatever
 * other version the other source holds; a contract of the repository without a
 * copy of its version in Microcks is primary and says so. A file the CLI was
 * given is never a primary source and plays no part. PO default: until
 * {@code config.yaml} names the primary source, it is the team's repository.
 */
final class SourceRoles {
   static final String PRIMARY = "primary";
   static final String SECONDARY = "secondary";
   static final String NO_MICROCKS_COPY = "no-microcks-copy";
   static final String NONE = "";

   private final Map<SourceKind, Set<ApiIdentity>> apisBySource;
   private final PrimarySource primary;

   private SourceRoles(Map<SourceKind, Set<ApiIdentity>> apisBySource, PrimarySource primary) {
      this.apisBySource = apisBySource;
      this.primary = primary;
   }

   static SourceRoles of(List<ContractAudited> audits, PrimarySource primary) {
      return new SourceRoles(audits.stream().collect(
            Collectors.groupingBy(ContractAudited::source, Collectors.mapping(SourceRoles::api, Collectors.toSet()))),
            primary);
   }

   /** {@code primary}, {@code secondary}, {@code no-microcks-copy}, or none. */
   String of(ContractAudited audited) {
      return switch (audited.source()) {
         case MICROCKS -> holds(SourceKind.GIT, audited) && primary == PrimarySource.GIT ? SECONDARY : PRIMARY;
         case GIT -> repositoryRole(audited);
         case FILE -> NONE;
      };
   }

   /**
    * The key of the primary copy of a secondary's API, among these audits: the
    * audit of the other source that holds the same API name and version.
    */
   static String primaryKeyOf(ContractAudited secondary, List<ContractAudited> audits) {
      return audits.stream().filter(other -> other.source() != secondary.source() && other.source() != SourceKind.FILE
            && api(other).equals(api(secondary))).map(ContractAudited::key).findFirst().orElse(NONE);
   }

   private String repositoryRole(ContractAudited audited) {
      if (!holds(SourceKind.MICROCKS, audited)) {
         return NO_MICROCKS_COPY;
      }
      return primary == PrimarySource.MICROCKS ? SECONDARY : PRIMARY;
   }

   private boolean holds(SourceKind source, ContractAudited audited) {
      return apisBySource.getOrDefault(source, Set.of()).contains(api(audited));
   }

   private static ApiIdentity api(ContractAudited audited) {
      return audited.audit().contract().api();
   }
}
