package io.github.qa.foundry.app.contract;

import io.github.qa.foundry.application.contract.command.AuditContractsHandler;
import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.application.contract.query.ListContractAuditsHandler;
import io.github.qa.foundry.application.contract.query.RetrieveContractAuditHandler;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.domain.contract.Ruleset;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.infrastructure.clock.SystemAuditClock;
import io.github.qa.foundry.infrastructure.forge.ForgeRoutes;
import io.github.qa.foundry.infrastructure.github.GitHubAccess;
import io.github.qa.foundry.infrastructure.openapi.YamlContractOutlines;
import io.github.qa.foundry.infrastructure.persistence.contract.InMemoryContractAudits;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;
import java.util.Map;

/**
 * Composition root of the contract audit (E1.9, E1.19): Contract governance's
 * use cases wired to Test design's open host service {@code ListTeamContracts}
 * (Microcks, then the team's GitHub repository an administrator bound to it),
 * the YAML outline reader, the built-in ruleset {@code foundry v1} and the
 * audits kept in the replica's memory.
 */
@Singleton
public class AuditWiring {
   @Produces
   @Singleton
   Ruleset ruleset() {
      return Ruleset.foundry();
   }

   @Produces
   @Singleton
   ContractOutlines contractOutlines() {
      return new YamlContractOutlines();
   }

   @Produces
   @Singleton
   ContractAudits contractAudits() {
      return new InMemoryContractAudits();
   }

   @Produces
   @Singleton
   ListTeamContractsHandler listTeamContracts(MicrocksContracts microcks, TeamSetups setups, TeamBindings bindings,
         GitHubAccess gitHub, RepositoryContracts repositories) {
      return new ListTeamContractsHandler(microcks, new RetrieveDeclaredContractFilesHandler(setups),
            new RepositoryDeclaration(bindings),
            new ForgeRoutes(Map.of(), Map.of(), Map.of(Forge.GITHUB, gitHub.files())), repositories);
   }

   @Produces
   @Singleton
   AuditContractsHandler auditContracts(ListTeamContractsHandler teamContracts, ContractOutlines outlines,
         Ruleset ruleset, ContractAudits audits) {
      return new AuditContractsHandler(teamContracts, outlines, ruleset, new SystemAuditClock(), audits);
   }

   @Produces
   @Singleton
   ListContractAuditsHandler listContractAudits(ContractAudits audits, Ruleset ruleset) {
      return new ListContractAuditsHandler(audits, ruleset);
   }

   @Produces
   @Singleton
   RetrieveContractAuditHandler retrieveContractAudit(ContractAudits audits) {
      return new RetrieveContractAuditHandler(audits);
   }
}
