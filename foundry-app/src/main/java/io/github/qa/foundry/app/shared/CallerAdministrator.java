package io.github.qa.foundry.app.shared;

import io.quarkus.security.identity.SecurityIdentity;
import jakarta.enterprise.context.RequestScoped;
import org.eclipse.microprofile.config.inject.ConfigProperty;

/**
 * Whether the caller administers the instance (E4.5): their OIDC identity lists
 * the group {@code foundry.admin.group} in its {@code groups} claim. A
 * translation at the boundary: no use case sees the identity.
 */
@RequestScoped
public class CallerAdministrator {
   private final SecurityIdentity identity;
   private final String group;

   public CallerAdministrator(SecurityIdentity identity,
         @ConfigProperty(name = "foundry.admin.group", defaultValue = "foundry-admins") String group) {
      this.identity = identity;
      this.group = group;
   }

   /** Refuses a caller who does not administer the instance. */
   public void check() {
      if (!identity.hasRole(group)) {
         throw new NotAnAdministrator();
      }
   }
}
