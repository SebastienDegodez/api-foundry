package io.github.qa.foundry.app.teamcontext;

import io.github.qa.foundry.app.shared.CallerTeamSpace;
import io.github.qa.foundry.application.design.query.FindRepositoryContracts;
import io.github.qa.foundry.application.design.query.FindRepositoryContractsHandler;
import io.github.qa.foundry.application.design.query.FoundContracts;
import io.github.qa.foundry.application.teamcontext.command.SetUpTeamSpace;
import io.github.qa.foundry.application.teamcontext.command.SetUpTeamSpaceHandler;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSetup;
import io.github.qa.foundry.application.teamcontext.query.RetrieveTeamSetupHandler;
import io.github.qa.foundry.domain.shared.BranchName;
import io.github.qa.foundry.domain.shared.ContractFilePattern;
import io.github.qa.foundry.domain.shared.RepositoryBranch;
import io.github.qa.foundry.domain.shared.RepositoryName;
import io.github.qa.foundry.domain.teamcontext.ContractSource;
import io.github.qa.foundry.domain.teamcontext.DeliveryChannel;
import io.github.qa.foundry.domain.teamcontext.DeliveryPlan;
import io.github.qa.foundry.domain.teamcontext.MicrocksLink;
import io.github.qa.foundry.domain.teamcontext.SetupAuthor;
import io.github.qa.foundry.domain.teamcontext.TeamSetup;
import io.quarkus.security.identity.SecurityIdentity;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.PUT;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.QueryParam;
import jakarta.ws.rs.core.MediaType;
import java.util.Optional;
import org.eclipse.microprofile.config.inject.ConfigProperty;

/**
 * The first launch of the caller's team space, stand-alone (E5.6): read it,
 * count the contract files of a GitHub or Azure DevOps repository on its branch
 * {@code main}, and record the choices, journaled under the caller's name.
 * Without {@code foundry.github-app.install-url}, the page answers no
 * installation link and the screen asks to see the administrator. Translates
 * the request into the domain's values; the rules live in the use cases.
 */
@Path("/api/team-space/setup")
@Produces(MediaType.APPLICATION_JSON)
public class TeamSetupResource {
   static final String MAIN = "main";

   private final RetrieveTeamSetupHandler retrieve;
   private final SetUpTeamSpaceHandler setUp;
   private final FindRepositoryContractsHandler find;
   private final CallerTeamSpace caller;
   private final SecurityIdentity identity;
   private final String gitHubAppInstallation;

   public TeamSetupResource(RetrieveTeamSetupHandler retrieve, SetUpTeamSpaceHandler setUp,
         FindRepositoryContractsHandler find, CallerTeamSpace caller, SecurityIdentity identity,
         @ConfigProperty(name = "foundry.github-app.install-url") Optional<String> gitHubAppInstallation) {
      this.retrieve = retrieve;
      this.setUp = setUp;
      this.find = find;
      this.caller = caller;
      this.identity = identity;
      this.gitHubAppInstallation = gitHubAppInstallation.filter(url -> !url.isBlank()).orElse(null);
   }

   @GET
   public SetupPage setup() {
      return new SetupPage(retrieve.handle(new RetrieveTeamSetup(caller.teamSpaceId())), gitHubAppInstallation);
   }

   @PUT
   @Consumes(MediaType.APPLICATION_JSON)
   public SetupPage setUp(SetupChoices choices) {
      SetupChoices chosen = Optional.ofNullable(choices).orElseGet(SetupChoices::none);
      TeamSetup setup = new TeamSetup(
            new ContractSource(new RepositoryName(chosen.chosenForge(), chosen.repository()),
                  new ContractFilePattern(chosen.contractFiles())),
            new DeliveryPlan(DeliveryChannel.named(chosen.delivery()), Optional.ofNullable(chosen.microcks())
                  .map(microcks -> MicrocksLink.of(microcks.url(), microcks.serviceAccount()))));
      return new SetupPage(
            setUp.handle(
                  new SetUpTeamSpace(caller.teamSpaceId(), new SetupAuthor(identity.getPrincipal().getName()), setup)),
            gitHubAppInstallation);
   }

   @GET
   @Path("contracts")
   public FoundContracts contracts(@QueryParam("forge") String forge, @QueryParam("repository") String repository,
         @QueryParam("files") String files) {
      RepositoryBranch branch = new RepositoryBranch(new RepositoryName(SetupChoices.forgeNamed(forge), repository),
            new BranchName(MAIN));
      return find.handle(new FindRepositoryContracts(caller.teamSpaceId(), branch, new ContractFilePattern(files)));
   }
}
