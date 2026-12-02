package io.github.qa.foundry.application.feature.firstlaunch;

import static org.junit.jupiter.api.Assertions.assertEquals;
import static org.junit.jupiter.api.Assertions.assertFalse;
import static org.junit.jupiter.api.Assertions.assertTrue;

import io.cucumber.java.en.Given;
import io.cucumber.java.en.Then;
import io.cucumber.java.en.When;
import io.github.qa.foundry.application.design.query.FindRepositoryContracts;
import io.github.qa.foundry.application.design.query.FindRepositoryContractsHandler;
import io.github.qa.foundry.application.design.query.FoundContracts;
import io.github.qa.foundry.application.teamcontext.api.RepositoryDeclaration;
import io.github.qa.foundry.application.teamcontext.command.SetUpTeamSpace;
import io.github.qa.foundry.application.teamcontext.command.SetUpTeamSpaceHandler;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSetup;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSetupHandler;
import io.github.qa.foundry.application.teamcontext.query.SetupOverview;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.Forge;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.RepositoryScope;
import io.github.qa.foundry.domain.teamcontext.SetupAuthor;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import java.util.List;
import java.util.Optional;

/**
 * Bindings of first-launch.feature: the scenarios enter through the use cases
 * of Team context ({@code SetUpTeamSpace}, {@code RetrieveTeamSetup}) and Test
 * design ({@code FindRepositoryContracts}), with in-memory team folders,
 * administrator bindings, setup journal and repository. Scenario names start
 * with their number (S1_…S3_) so that {@code -Dcucumber.filter.name="^S1_"}
 * runs one scenario.
 */
public class FirstLaunchSteps {
   private static final String MAIN = "main";
   private static final String PATTERN = "**/openapi.{yaml,json}";
   private static final String REPOSITORY = "payments/order-api";

   private final InMemoryTeamSetups setups = new InMemoryTeamSetups();
   private final InMemoryContractFiles files = new InMemoryContractFiles();
   private final InMemoryTeamBindings bindings = new InMemoryTeamBindings();
   private final SetUpTeamSpaceHandler setUp = new SetUpTeamSpaceHandler(setups, bindings, bindings);
   private final RetrieveTeamSetupHandler retrieve = new RetrieveTeamSetupHandler(setups);
   private final FindRepositoryContractsHandler find = new FindRepositoryContractsHandler(files,
         new RepositoryDeclaration(bindings));

   private TeamSpaceId teamSpace;
   private FoundContracts found;

   @Given("l'administrateur a ouvert à l'espace « {word} » les dépôts GitHub « {word} »")
   public void administratorBinds(String name, String scope) {
      bindings.bind(new TeamSpaceId(name), new RepositoryScope(Forge.GITHUB, scope));
   }

   @Given("l'espace « {word} » à son premier lancement")
   public void firstLaunch(String name) {
      teamSpace = new TeamSpaceId(name);
      assertTrue(retrieve.handle(new RetrieveTeamSetup(teamSpace)).firstLaunch(),
            "the team space is at its first launch");
   }

   @Given("la branche « {word} » du dépôt GitHub « {word} » contient « {word} », « {word} », « {word} » et « {word} »")
   public void branchHolds(String branch, String repository, String first, String second, String third, String fourth) {
      files.hold(branch(repository, branch), List.of(first, second, third, fourth));
   }

   @When("Nadia renseigne les contrats « {word} » du dépôt « {word} » et la livraison « {word} »")
   public void fillsContractsAndDelivery(String pattern, String repository, String delivery) {
      found = find
            .handle(new FindRepositoryContracts(teamSpace, branch(repository, MAIN), new ContractFilePattern(pattern)));
      finish(repository, pattern, delivery);
   }

   @When("Nadia termine le premier lancement en ignorant l'étape Microcks")
   public void finishesWithoutMicrocks() {
      finish(REPOSITORY, PATTERN, "pull-requests");
   }

   @When("Nadia termine le premier lancement avec la livraison « {word} » et l'IA « aucune »")
   public void finishesWithDeliveryAndNoAi(String delivery) {
      finish(REPOSITORY, PATTERN, delivery);
   }

   @Then("{int} contrats sont trouvés dans « {word} »")
   public void contractsFound(int count, String repository) {
      assertEquals(count, found.count());
      assertEquals(List.of("orders/openapi.yaml", "refunds/openapi.json", "openapi.yaml"), found.paths());
   }

   @Then("l'espace « {word} » est opérationnel, sans premier lancement à refaire")
   public void operational(String name) {
      SetupOverview overview = overview(name);
      assertEquals(List.of(name + " nadia " + REPOSITORY), bindings.journaled());
      assertFalse(overview.firstLaunch());
      assertEquals(REPOSITORY, overview.repository());
      assertEquals(PATTERN, overview.contractFiles());
      assertEquals("pull-requests", overview.delivery());
   }

   @Then("le bandeau « Working without Microcks » est indiqué pour l'espace « {word} »")
   public void withoutMicrocks(String name) {
      SetupOverview overview = overview(name);
      assertFalse(overview.firstLaunch());
      assertTrue(overview.withoutMicrocks(), "the space works without Microcks");
   }

   @Then("aucune installation d'application GitHub n'est demandée pour l'espace « {word} »")
   public void noGitHubApp(String name) {
      SetupOverview overview = overview(name);
      assertEquals("zip", overview.delivery());
      assertFalse(overview.gitHubAppRequired(), "ZIP only asks for no GitHub App");
   }

   @Then("l'espace « {word} » génère sans IA")
   public void generatesWithoutAi(String name) {
      assertEquals("none", overview(name).ai());
   }

   private void finish(String repository, String pattern, String delivery) {
      TeamSetup setup = new TeamSetup(
            new ContractSource(new RepositoryName(Forge.GITHUB, repository), new ContractFilePattern(pattern)),
            new DeliveryPlan(DeliveryChannel.named(delivery), Optional.empty()));
      setUp.handle(new SetUpTeamSpace(teamSpace, new SetupAuthor("nadia"), setup));
   }

   private SetupOverview overview(String name) {
      return retrieve.handle(new RetrieveTeamSetup(new TeamSpaceId(name)));
   }

   private static RepositoryBranch branch(String repository, String branch) {
      return new RepositoryBranch(new RepositoryName(Forge.GITHUB, repository), new BranchName(branch));
   }
}
