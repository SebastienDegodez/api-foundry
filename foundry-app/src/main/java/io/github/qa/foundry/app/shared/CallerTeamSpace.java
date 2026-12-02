package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.quarkus.security.identity.SecurityIdentity;
import io.quarkus.vertx.http.runtime.CurrentVertxRequest;
import jakarta.enterprise.context.RequestScoped;
import java.util.List;

/**
 * The team space of the current request (§11 Isolation, PRD H12): the caller's
 * OIDC identity lists their team spaces in its {@code groups} claim, read as
 * roles. The {@code Foundry-Team-Space} header names the one the caller works
 * in; without it, the caller's only team space. A translation at the boundary:
 * no use case sees the identity.
 */
@RequestScoped
public class CallerTeamSpace {
   static final String HEADER = "Foundry-Team-Space";

   private final SecurityIdentity identity;
   private final CurrentVertxRequest request;

   public CallerTeamSpace(SecurityIdentity identity, CurrentVertxRequest request) {
      this.identity = identity;
      this.request = request;
   }

   /**
    * The team space the request works in; refused when the caller does not belong
    * to the one they name, or names none while belonging to none or several.
    */
   public TeamSpaceId teamSpaceId() {
      String named = request.getCurrent().request().getHeader(HEADER);
      if (named != null) {
         return member(named);
      }
      List<String> teamSpaces = identity.getRoles().stream().filter(TeamSpaceId::isTeamSpace).toList();
      if (teamSpaces.size() != 1) {
         throw new TeamSpaceNotChosen();
      }
      return new TeamSpaceId(teamSpaces.get(0));
   }

   private TeamSpaceId member(String named) {
      if (!TeamSpaceId.isTeamSpace(named) || !identity.hasRole(named)) {
         throw new NotATeamSpaceMember(named);
      }
      return new TeamSpaceId(named);
   }
}
