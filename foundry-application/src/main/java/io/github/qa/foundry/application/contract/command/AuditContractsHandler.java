package io.github.qa.foundry.application.contract.command;

import io.github.qa.foundry.application.contract.port.AuditClock;
import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.application.contract.query.AuditOverview;
import io.github.qa.foundry.application.contract.query.OwnedAudits;
import io.github.qa.foundry.application.contract.query.TeamRulesets;
import io.github.qa.foundry.application.design.api.ListTeamContracts;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.api.TeamContract;
import io.github.qa.foundry.application.design.api.TeamContracts;
import io.github.qa.foundry.domain.contract.AuditedContract;
import io.github.qa.foundry.domain.contract.ContractAudit;
import io.github.qa.foundry.domain.contract.ContractAudited;
import io.github.qa.foundry.domain.contract.ContractOrigin;
import io.github.qa.foundry.domain.contract.ContractOutline;
import io.github.qa.foundry.domain.contract.Ruleset;
import io.github.qa.foundry.domain.contract.SourceKind;
import java.time.Instant;
import java.util.ArrayList;
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Handles {@link AuditContracts}: each contract Test design finds for the team
 * space whose API the team may change, its own or a common one (API ownership
 * rule: the audit of another team's API is that team's alone, §11 Isolation),
 * outlined then audited by the team's ruleset (E1.18), its
 * {@code ContractAudited} recorded at the same time for all; answers the team
 * space's audits (E1.9). A contract that cannot be read or audited is left out,
 * logged with its key and listed as unreadable in the answer; the others are
 * audited.
 */
public final class AuditContractsHandler {
   private static final System.Logger LOG = System.getLogger(AuditContractsHandler.class.getName());

   private final ListTeamContractsHandler teamContracts;
   private final ContractOutlines outlines;
   private final TeamRulesets rulesets;
   private final AuditClock clock;
   private final ContractAudits audits;
   private final OwnedAudits owned;

   public AuditContractsHandler(ListTeamContractsHandler teamContracts, ContractOutlines outlines,
         TeamRulesets rulesets, AuditClock clock, ContractAudits audits, OwnedAudits owned) {
      this.teamContracts = teamContracts;
      this.outlines = outlines;
      this.rulesets = rulesets;
      this.clock = clock;
      this.audits = audits;
      this.owned = owned;
   }

   public AuditOverview handle(AuditContracts command) {
      Ruleset ruleset = rulesets.of(command.teamSpaceId());
      TeamContracts contracts = teamContracts.handle(new ListTeamContracts(command.teamSpaceId()));
      Instant now = clock.now();
      List<String> unreadable = new ArrayList<>();
      List<ContractAudited> audited = contracts.contracts().stream()
            .filter(contract -> contract.owner().admits(command.teamSpaceId()))
            .flatMap(contract -> audited(contract, ruleset, now, unreadable).stream()).toList();
      answered(contracts).forEach(source -> audits.replace(command.teamSpaceId(), source,
            contracts.repository().filter(read -> source == SourceKind.GIT),
            audited.stream().filter(audit -> audit.source() == source).toList()));
      return owned.overview(command.teamSpaceId(), contracts.unreached(), unreadable);
   }

   /**
    * The sources that answered: their audits replace the previous ones; a source
    * that did not answer keeps its last audits.
    */
   private static List<SourceKind> answered(TeamContracts contracts) {
      return Stream.of(SourceKind.MICROCKS, SourceKind.GIT)
            .filter(source -> !contracts.unreached().contains(source.identifier())).toList();
   }

   /**
    * One contract that cannot be audited, whatever the reason, its origin
    * included, is left out: it never stops the audit of the others, and it never
    * vanishes silently. The log names its key and why, never what the parser
    * quoted of its content.
    */
   private Optional<ContractAudited> audited(TeamContract contract, Ruleset ruleset, Instant now,
         List<String> unreadable) {
      String key = contract.source() + ":" + contract.artifact();
      try {
         ContractOrigin origin = new ContractOrigin(SourceKind.named(contract.source()), contract.artifact());
         ContractOutline outline = outlines.outline(contract.content());
         return Optional.of(new ContractAudited(
               new ContractAudit(new AuditedContract(outline.api(), origin), ruleset.audit(outline)), now));
      } catch (RuntimeException failed) {
         LOG.log(System.Logger.Level.WARNING, "Left the contract {0} out of the audit: {1}", printable(key),
               why(failed));
         unreadable.add(key);
         return Optional.empty();
      }
   }

   /**
    * {@code DUPLICATE_KEY} for a refused contract, the failure's class otherwise.
    */
   private static String why(RuntimeException failed) {
      if (failed instanceof ContractNotReadable refused) {
         return refused.reason().name();
      }
      return failed.getClass().getSimpleName();
   }

   /** A key with its line breaks and other control characters escaped. */
   private static String printable(String key) {
      StringBuilder printable = new StringBuilder();
      key.codePoints().forEach(character -> printable.append(
            Character.isISOControl(character) ? String.format("\\u%04x", character) : Character.toString(character)));
      return printable.toString();
   }
}
