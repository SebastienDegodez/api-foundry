package io.github.qa.foundry.application.contract.command;

import io.github.qa.foundry.application.contract.port.AuditClock;
import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.application.contract.query.AuditOverview;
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
 * space, outlined then audited by the team's ruleset (E1.18), its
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

   public AuditContractsHandler(ListTeamContractsHandler teamContracts, ContractOutlines outlines,
         TeamRulesets rulesets, AuditClock clock, ContractAudits audits) {
      this.teamContracts = teamContracts;
      this.outlines = outlines;
      this.rulesets = rulesets;
      this.clock = clock;
      this.audits = audits;
   }

   public AuditOverview handle(AuditContracts command) {
      Ruleset ruleset = rulesets.of(command.teamSpaceId());
      TeamContracts contracts = teamContracts.handle(new ListTeamContracts(command.teamSpaceId()));
      Instant now = clock.now();
      List<String> unreadable = new ArrayList<>();
      List<ContractAudited> audited = contracts.contracts().stream()
            .flatMap(contract -> audited(contract, ruleset, now, unreadable).stream()).toList();
      answered(contracts).forEach(source -> audits.replace(command.teamSpaceId(), source,
            audited.stream().filter(audit -> audit.source() == source).toList()));
      return AuditOverview.of(ruleset, audits.of(command.teamSpaceId()), contracts.unreached(), unreadable);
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
    * One contract that cannot be audited, whatever the reason, is left out: it
    * never stops the audit of the others, and it never vanishes silently.
    */
   private Optional<ContractAudited> audited(TeamContract contract, Ruleset ruleset, Instant now,
         List<String> unreadable) {
      ContractOrigin origin = new ContractOrigin(SourceKind.named(contract.source()), contract.artifact());
      try {
         ContractOutline outline = outlines.outline(contract.content());
         return Optional.of(new ContractAudited(
               new ContractAudit(new AuditedContract(outline.api(), origin), ruleset.audit(outline)), now));
      } catch (RuntimeException failed) {
         LOG.log(System.Logger.Level.WARNING, "Left the contract {0} out of the audit: {1}", origin.key(),
               failed.getMessage());
         unreadable.add(origin.key());
         return Optional.empty();
      }
   }
}
