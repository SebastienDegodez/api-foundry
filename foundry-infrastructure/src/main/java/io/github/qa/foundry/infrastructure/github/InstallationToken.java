package io.github.qa.foundry.infrastructure.github;

/**
 * An installation token of the GitHub App, limited to one repository and to the
 * permissions one exchange needs. Never shown.
 */
final class InstallationToken {
   private final String value;

   InstallationToken(String value) {
      this.value = value;
   }

   String value() {
      return value;
   }

   /** Never the token. */
   @Override
   public String toString() {
      return "InstallationToken[****]";
   }
}
