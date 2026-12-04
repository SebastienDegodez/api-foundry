package io.github.qa.foundry.app.shared;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.quarkus.security.identity.SecurityIdentity;
import io.quarkus.vertx.http.runtime.CurrentVertxRequest;
import jakarta.enterprise.context.RequestScoped;
import java.util.List;
import org.eclipse.microprofile.config.inject.ConfigProperty;

/**
 * The team space of the current request (§11 Isolation, PRD H12): the caller's
 * OIDC identity lists their team spaces in its {@code groups} claim, read as
 * roles. The {@code Foundry-Team-Space} header names the one the caller works
 * in; without it, the caller's only team space. The group of the instance's
 * administrators ({@code foundry.admin.group}) is never a team space. A
 * translation at the boundary: no use case sees the identity.
 */
@RequestScoped
public class CallerTeamSpace {
   static final String HEADER = "Foundry-Team-Space";

   private final SecurityIdentity identity;
   private final CurrentVertxRequest request;
   private final String administrators;

   public CallerTeamSpace(SecurityIdentity identity, CurrentVertxRequest request,
         @ConfigProperty(name = "foundry.admin.group", defaultValue = "foundry-admins") String administrators) {
      this.identity = identity;
      this.request = request;
      this.administrators = administrators;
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
      List<String> teamSpaces = identity.getRoles().stream().filter(TeamSpaceId::isTeamSpace)
            .filter(role -> !role.equals(administrators)).toList();
      if (teamSpaces.size() != 1) {
         throw new TeamSpaceNotChosen();
      }
      return new TeamSpaceId(teamSpaces.get(0));
   }

   private TeamSpaceId member(String named) {
      if (!TeamSpaceId.isTeamSpace(named) || named.equals(administrators) || !identity.hasRole(named)) {
         throw new NotATeamSpaceMember(named);
      }
      return new TeamSpaceId(named);
   }
}
