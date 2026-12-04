package io.github.qa.foundry.application.design.query;

import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.port.ContractReader;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.teamcontext.api.RetrieveTrafficMappingsHandler;
import io.github.qa.foundry.domain.design.CorrespondenceTable;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.List;

/**
 * The correspondences a team space binds its flows by (E2.4, §14): each
 * contract it owns or shares (§11 Isolation, API ownership rule), read through
 * {@code ListTeamContracts}, an API in both sources being one API, with its
 * name, its Microcks label {@value #LABEL} and the lines of its
 * {@code .foundry/mappings.yaml} that name it. Reads only.
 */
public final class TrafficFlows {
   static final String LABEL = "foundry.service-name";

   private final TeamRestContracts contracts;
   private final MicrocksContracts microcks;
   private final RetrieveTrafficMappingsHandler mappings;

   public TrafficFlows(ListTeamContractsHandler teamContracts, ContractReader contractReader,
         MicrocksContracts microcks, RetrieveTrafficMappingsHandler mappings) {
      this.contracts = new TeamRestContracts(teamContracts, contractReader);
      this.microcks = microcks;
      this.mappings = mappings;
   }

   /** The contracts of the team space, read, git first. */
   TeamRestContracts.Read contracts(TeamSpaceId teamSpaceId) {
      return contracts.of(teamSpaceId);
   }

   /** The table its flows are bound by, from these contracts. */
   CorrespondenceTable table(TeamSpaceId teamSpaceId, TeamRestContracts.Read read) {
      return new CorrespondenceTable(List.of());
   }
}
