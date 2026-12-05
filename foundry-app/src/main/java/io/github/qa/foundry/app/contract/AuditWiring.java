package io.github.qa.foundry.app.contract;

import io.github.qa.foundry.application.contract.api.ClassifyCompatibilityHandler;
import io.github.qa.foundry.application.contract.query.ListContractSourcesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrievePrimarySourceHandler;
import io.github.qa.foundry.application.contract.query.OwnedAudits;
import io.github.qa.foundry.application.design.api.ApiOwnership;
import io.github.qa.foundry.application.contract.command.AuditContractsHandler;
import io.github.qa.foundry.application.contract.port.ContractAudits;
import io.github.qa.foundry.application.contract.port.ContractOutlines;
import io.github.qa.foundry.application.contract.query.ListAuditRulesHandler;
import io.github.qa.foundry.application.contract.query.ListContractAuditsHandler;
import io.github.qa.foundry.application.contract.query.RetrieveContractAuditHandler;
import io.github.qa.foundry.application.contract.query.TeamRulesets;
import io.github.qa.foundry.application.design.api.ListTeamContractsHandler;
import io.github.qa.foundry.application.design.port.MicrocksContracts;
import io.github.qa.foundry.application.design.port.RepositoryContracts;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.api.RetrieveAuditRuleChoicesHandler;
import io.github.qa.foundry.application.teamcontext.api.RetrieveDeclaredContractFilesHandler;
import io.github.qa.foundry.application.teamcontext.port.TeamBindings;
import io.github.qa.foundry.application.teamcontext.port.TeamSetups;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.infrastructure.clock.SystemAuditClock;
import io.github.qa.foundry.infrastructure.filesystem.FileSystemTeamAuditRules;
import io.github.qa.foundry.infrastructure.forge.ForgeRoutes;
import io.github.qa.foundry.infrastructure.azuredevops.AzureDevOpsAccess;
import io.github.qa.foundry.infrastructure.github.GitHubAccess;
import io.github.qa.foundry.infrastructure.openapi.YamlContractOutlines;
import io.github.qa.foundry.infrastructure.persistence.contract.FileContractAudits;
import jakarta.enterprise.inject.Produces;
import jakarta.inject.Singleton;
import java.nio.file.Path;
import java.util.Map;
import org.eclipse.microprofile.config.inject.ConfigProperty;

/**
 * Composition root of the contract audit (E1.9, E1.19): Contract governance's
 * use cases wired to Test design's open host service {@code ListTeamContracts}
 * (Microcks, then the team's GitHub repository an administrator bound to it),
 * the YAML outline reader, the ruleset of each team space (its
 * {@code .foundry/rules/audit.yaml}, else {@code foundry v1}) and the audits
 * kept in the replica's memory.
 */
@Singleton
public class AuditWiring {
   /**
    * The ruleset of each team space: its own {@code .foundry/rules/audit.yaml}
    * under {@code foundry.team-spaces.directory}, read at each audit, or
    * {@code foundry v1} without it (E1.18).
    */
   @Produces
   @Singleton
   TeamRulesets teamRulesets(@ConfigProperty(name = "foundry.team-spaces.directory") Path directory) {
      return new TeamRulesets(new RetrieveAuditRuleChoicesHandler(new FileSystemTeamAuditRules(directory)));
   }

   @Produces
   @Singleton
   ContractOutlines contractOutlines() {
      return new YamlContractOutlines();
   }

   /**
    * The last audits of every team space, beside its decision journal in the
    * directory set by {@code foundry.decisions.directory}, which replicas share
    * (E1.9, PRD §11 Scalability).
    */
   @Produces
   @Singleton
   ContractAudits contractAudits(@ConfigProperty(name = "foundry.decisions.directory") Path directory) {
      return new FileContractAudits(directory);
   }

   @Produces
   @Singleton
   ListTeamContractsHandler listTeamContracts(ApiOwnership ownership, MicrocksContracts microcks, TeamSetups setups,
         TeamBindings bindings, GitHubAccess gitHub, AzureDevOpsAccess azureDevOps, RepositoryContracts repositories) {
      return new ListTeamContractsHandler(ownership, microcks, new RetrieveDeclaredContractFilesHandler(setups),
            new RepositoryDeclaration(bindings), new ForgeRoutes(Map.of(), Map.of(),
                  Map.of(Forge.GITHUB, gitHub.files(), Forge.AZURE_DEVOPS, azureDevOps.files())),
            repositories);
   }

   @Produces
   @Singleton
   AuditContractsHandler auditContracts(ListTeamContractsHandler teamContracts, ContractOutlines outlines,
         TeamRulesets rulesets, ContractAudits audits, OwnedAudits owned) {
      return new AuditContractsHandler(teamContracts, outlines, rulesets, new SystemAuditClock(), audits, owned);
   }

   @Produces
   @Singleton
   ListContractAuditsHandler listContractAudits(OwnedAudits owned) {
      return new ListContractAuditsHandler(owned);
   }

   @Produces
   @Singleton
   ListAuditRulesHandler listAuditRules(TeamRulesets rulesets) {
      return new ListAuditRulesHandler(rulesets);
   }

   @Produces
   @Singleton
   RetrieveContractAuditHandler retrieveContractAudit(OwnedAudits owned) {
      return new RetrieveContractAuditHandler(owned);
   }

   /**
    * The saved audits as the API ownership rule lets each team see them now.
    */
   @Produces
   @Singleton
   OwnedAudits ownedAudits(ContractAudits audits, ApiOwnership ownership, TeamSetups setups,
         RetrievePrimarySourceHandler primarySource) {
      return new OwnedAudits(audits, ownership, new RetrieveDeclaredContractFilesHandler(setups), primarySource);
   }

   /** The primary and secondary source of each contract (E2.4). */
   @Produces
   @Singleton
   ListContractSourcesHandler listContractSources(ListTeamContractsHandler teamContracts, ContractOutlines outlines,
         RetrievePrimarySourceHandler primarySource, ClassifyCompatibilityHandler classify) {
      return new ListContractSourcesHandler(teamContracts, outlines, primarySource, classify);
   }
}
