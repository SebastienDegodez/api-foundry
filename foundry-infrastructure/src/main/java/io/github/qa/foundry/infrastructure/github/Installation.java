package io.github.qa.foundry.infrastructure.github;

import com.fasterxml.jackson.databind.JsonNode;
import java.util.List;
import java.util.Optional;

/**
 * The GitHub App's installation on one repository: its identifier and the
 * permissions the organisation granted it ({@code contents: write}), read
 * before any token is asked for.
 */
record Installation(long id, JsonNode permissions) {
   private static final String WRITE = "write";

   /**
    * The first of these permissions the installation may not write, named as
    * GitHub names it ({@code contents:write}).
    */
   Optional<String> missingWrite(List<String> needed) {
      return needed.stream().filter(permission -> !WRITE.equals(permissions.path(permission).asText()))
            .map(permission -> permission + ":" + WRITE).findFirst();
   }
}
