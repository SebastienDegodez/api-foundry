package io.github.qa.foundry.application.contract.command;

import io.github.qa.foundry.application.contract.port.AuditClock;
import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.application.contract.port.ContractNotReadable;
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
import java.util.Optional;

/**
 * Handles {@link AuditContracts}: each contract Test design finds for the team
 * space, outlined then audited by the ruleset, its {@code ContractAudited}
 * recorded at the same time for all; answers the team space's audits (E1.9). A
 * contract no rule can read is left out; the others are audited.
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
      contracts.contracts().stream().flatMap(contract -> audited(contract, now).stream())
            .forEach(audited -> audits.record(command.teamSpaceId(), audited));
      return AuditOverview.of(ruleset.identity(), audits.of(command.teamSpaceId()), contracts.unreached());
   }

   private Optional<ContractAudited> audited(TeamContract contract, Instant now) {
      try {
         ContractOutline outline = outlines.outline(contract.content());
         ContractOrigin origin = new ContractOrigin(SourceKind.named(contract.source()), contract.artifact());
         return Optional.of(new ContractAudited(
               new ContractAudit(new AuditedContract(outline.api(), origin), ruleset.audit(outline)), now));
      } catch (ContractNotReadable unreadable) {
         return Optional.empty();
      }
   }
}
