package io.github.qa.foundry.application.contract.command;

import io.github.qa.foundry.application.contract.port.AuditClock;
import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.application.contract.query.AuditOverview;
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
import java.util.List;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * Handles {@link AuditContracts}: each contract Test design finds for the team
 * space, outlined then audited by the ruleset, its {@code ContractAudited}
 * recorded at the same time for all; answers the team space's audits (E1.9). A
 * contract that cannot be read or audited is left out; the others are audited.
 */
public final class AuditContractsHandler {
   private final ListTeamContractsHandler teamContracts;
   private final ContractOutlines outlines;
   private final Ruleset ruleset;
   private final AuditClock clock;
   private final ContractAudits audits;

   public AuditContractsHandler(ListTeamContractsHandler teamContracts, ContractOutlines outlines, Ruleset ruleset,
         AuditClock clock, ContractAudits audits) {
      this.teamContracts = teamContracts;
      this.outlines = outlines;
      this.ruleset = ruleset;
      this.clock = clock;
      this.audits = audits;
   }

   public AuditOverview handle(AuditContracts command) {
      TeamContracts contracts = teamContracts.handle(new ListTeamContracts(command.teamSpaceId()));
      Instant now = clock.now();
      List<ContractAudited> audited = contracts.contracts().stream()
            .flatMap(contract -> audited(contract, now).stream()).toList();
      answered(contracts).forEach(source -> audits.replace(command.teamSpaceId(), source,
            audited.stream().filter(audit -> audit.source() == source).toList()));
      return AuditOverview.of(ruleset.identity(), audits.of(command.teamSpaceId()), contracts.unreached());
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
    * never stops the audit of the others.
    */
   private Optional<ContractAudited> audited(TeamContract contract, Instant now) {
      try {
         ContractOutline outline = outlines.outline(contract.content());
         ContractOrigin origin = new ContractOrigin(SourceKind.named(contract.source()), contract.artifact());
         return Optional.of(new ContractAudited(
               new ContractAudit(new AuditedContract(outline.api(), origin), ruleset.audit(outline)), now));
      } catch (RuntimeException unreadable) {
         return Optional.empty();
      }
   }
}
