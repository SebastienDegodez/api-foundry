package io.github.qa.foundry.cli;

import io.github.qa.foundry.infrastructure.foundry.FoundryInstance;
import java.util.Optional;

/**
 * The shared Foundry instance a command works on (E5.4): {@code --foundry-url},
 * else {@code FOUNDRY_URL}; the person's bearer token in {@code FOUNDRY_TOKEN},
 * which never travels over plain HTTP outside the loopback interface; the team
 * space and the language the refusals come back in.
 */
final class FoundryConnection {
   private FoundryConnection() {
   }

   static FoundryInstance of(Environment environment, String foundryUrl, String teamSpace, Messages messages) {
      String address = environment.value(foundryUrl, "FOUNDRY_URL")
            .orElseThrow(() -> new UsageRefused("usage.foundry-url"));
      Optional<String> token = environment.value(null, "FOUNDRY_TOKEN").filter(text -> !text.isBlank());
      try {
         return FoundryInstance.at(HttpAddress.of("--foundry-url", address), token,
               environment.value(teamSpace, "FOUNDRY_TEAM_SPACE"), messages.language().tag());
      } catch (IllegalArgumentException insecure) {
         throw new UsageRefused("usage.foundry-url-insecure", address);
      }
   }

   static FoundryInstance of(Environment environment, InstanceOptions options, Messages messages) {
      return of(environment, options.foundryUrl, options.teamSpace, messages);
   }
}
