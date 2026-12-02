package io.github.qa.foundry.infrastructure.github;

import com.fasterxml.jackson.databind.JsonNode;
import java.util.List;
import java.util.Optional;

/**
 * An installation token of the GitHub App, limited to one repository, and the
 * permissions GitHub granted it ({@code contents: write}). Never shown.
 */
final class InstallationToken {
   private static final String WRITE = "write";

   private final String value;
   private final JsonNode permissions;

   InstallationToken(String value, JsonNode permissions) {
      this.value = value;
      this.permissions = permissions;
   }

   String value() {
      return value;
   }

   /**
    * The first of these permissions the token may not write, named as GitHub names
    * it ({@code contents:write}).
    */
   Optional<String> missingWrite(List<String> needed) {
      return needed.stream().filter(permission -> !WRITE.equals(permissions.path(permission).asText()))
            .map(permission -> permission + ":" + WRITE).findFirst();
   }

   /** Never the token. */
   @Override
   public String toString() {
      return "InstallationToken[****, permissions=" + permissions + "]";
   }
}
