package io.github.qa.foundry.domain.shared;

import java.util.Arrays;
import java.util.Locale;

/**
 * The git forge a repository lives on (E1.1, E1.5), named as a team names it in
 * its settings ({@code github}, {@code azure-devops}), with the number of
 * segments its repositories are named by ({@code owner/name} on GitHub,
 * {@code organization/project/repository} on Azure DevOps). A repository always
 * carries its forge, so each gateway reaches only the repositories of its own
 * forge. Shared kernel.
 */
public enum Forge {
   GITHUB("GitHub", 2), AZURE_DEVOPS("Azure DevOps", 3);

   private final String displayName;
   private final int segments;

   Forge(String displayName, int segments) {
      this.displayName = displayName;
      this.segments = segments;
   }

   /**
    * The forge of this name ({@code github}, {@code azure-devops}); refused with
    * {@link RepositoryLocationInvalid} otherwise.
    */
   public static Forge named(String text) {
      return Arrays.stream(values()).filter(forge -> forge.identifier().equals(text)).findFirst()
            .orElseThrow(() -> new RepositoryLocationInvalid(String.valueOf(text)));
   }

   /** Its name in settings and requests: {@code github}, {@code azure-devops}. */
   public String identifier() {
      return name().toLowerCase(Locale.ROOT).replace('_', '-');
   }

   /** Its name for a person: {@code GitHub}, {@code Azure DevOps}. */
   public String displayName() {
      return displayName;
   }

   /**
    * A repository name as this forge keeps it: GitHub names owners and
    * repositories regardless of case, so {@code Payments/Order-API} is
    * {@code payments/order-api}; Azure DevOps names stay as written, as a person
    * reads them, and its bindings still cover them whatever their case (an
    * organization, a project and a repository are named regardless of case there
    * too).
    */
   public String normalized(String name) {
      return this == GITHUB ? String.valueOf(name).toLowerCase(Locale.ROOT) : name;
   }

   /**
    * Refuses, with {@link RepositoryLocationInvalid}, a text that is not the start
    * of this forge's repository names: at least one segment, fewer than a
    * repository has ({@code owner} on GitHub; {@code organization} or
    * {@code organization/project} on Azure DevOps).
    */
   public void requirePrefix(String text) {
      GitNames.between(text, 1, segments - 1);
   }

   int segments() {
      return segments;
   }
}
