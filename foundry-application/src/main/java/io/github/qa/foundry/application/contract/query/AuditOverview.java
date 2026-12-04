package io.github.qa.foundry.application.contract.query;

import io.github.qa.foundry.domain.contract.AuditedRuleset;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.Findings;
import io.github.qa.foundry.domain.contract.RuleIdentity;
import io.github.qa.foundry.domain.contract.SourceKind;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import io.github.qa.foundry.domain.shared.PrimarySource;
import java.time.Instant;
import java.util.Comparator;
import java.util.List;
import java.util.Optional;
import java.util.Set;

/**
 * Read Model of the Audit screen's zones 1 and 2 (E1.9, E1.18): the ruleset the
 * latest audit ran and the rules disabled in it, as the audits recorded them
 * (never the team's current rules file, which may have changed since), each
 * audited contract of the team space with its ruleset, counts and the time of
 * its last audit, whether its API is common (API ownership rule) and the part
 * its source plays among the sources of its API (E2.4), the sources that did
 * not answer the last run and the contracts it could not audit. Without any
 * audit, the ruleset is empty.
 */
public record AuditOverview(String ruleset, List<String> disabledRules, List<AuditSummary> contracts,
      List<String> unreached, List<String> unreadable) {
   public AuditOverview {
      disabledRules = List.copyOf(disabledRules);
      contracts = List.copyOf(contracts);
      unreached = List.copyOf(unreached);
      unreadable = List.copyOf(unreadable);
   }

   /**
    * The overview of these audits, named after the ruleset of the latest one; the
    * contracts left out of the run by their key
    * ({@code microcks:Order API-1.3.yaml}); a contract read in Microcks whose API
    * is among these common APIs is marked common; the part of each source as the
    * team designates its primary source (E2.4).
    */
   public static AuditOverview of(List<ContractAudited> audits, List<String> unreached, List<String> unreadable,
         Set<ApiIdentity> common, PrimarySource primary) {
      Optional<AuditedRuleset> latest = audits.stream().max(Comparator.comparing(ContractAudited::auditedAt))
            .map(audited -> audited.audit().report().ruleset());
      return new AuditOverview(latest.map(AuditedRuleset::text).orElse(""), latest
            .map(ruleset -> ruleset.disabled().values().stream().map(RuleIdentity::text).toList()).orElse(List.of()),
            summaries(audits, common, primary), unreached, unreadable);
   }

   private static List<AuditSummary> summaries(List<ContractAudited> audits, Set<ApiIdentity> common,
         PrimarySource primary) {
      SourceRoles roles = SourceRoles.of(audits, primary);
      return audits.stream().map(audited -> AuditSummary.of(audited, common, roles.of(audited))).toList();
   }

   /**
    * One audited contract: its key, API, source, artifact, the ruleset its audit
    * ran, counts, time, whether its API is common: no team owns it, and the part
    * of its source: {@code primary}, {@code secondary}, {@code no-microcks-copy}
    * (primary, with no copy in Microcks), or empty for a file.
    */
   public record AuditSummary(String key, String apiName, String apiVersion, String source, String artifact,
         String ruleset, long errors, long warnings, Instant auditedAt, boolean common, String role) {
      static AuditSummary of(ContractAudited audited, Set<ApiIdentity> common, String role) {
         Findings findings = audited.audit().report().findings();
         return new AuditSummary(audited.key(), audited.audit().contract().api().name().value(),
               audited.audit().contract().api().version().value(),
               audited.audit().contract().origin().source().identifier(),
               audited.audit().contract().origin().artifact(), audited.audit().report().ruleset().text(),
               findings.errors(), findings.warnings(), audited.auditedAt(),
               audited.source() == SourceKind.MICROCKS && common.contains(audited.audit().contract().api()), role);
      }
   }
}
