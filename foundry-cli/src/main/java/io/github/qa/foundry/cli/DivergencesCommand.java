package io.github.qa.foundry.cli;

import com.fasterxml.jackson.databind.JsonNode;
import java.io.PrintStream;
import java.util.List;
import java.util.concurrent.Callable;
import java.util.stream.StreamSupport;
import picocli.CommandLine.Command;
import picocli.CommandLine.Mixin;
import picocli.CommandLine.Option;

/**
 * {@code foundry divergences}: the field-level divergences between the
 * contracts of the team space and their traffic, as the Contract vs traffic
 * screen lists them (E2.9, E2.11, E5.4), for every API or the one named by
 * {@code --api "<name>:<version>"}. Exits {@code 2} when a divergence is
 * listed, so that a pipeline stops on it, {@code 1} when none is but a contract
 * could not be reached (nothing was compared for it), {@code 0} otherwise: an
 * API that diverges nowhere, or is not observed, has nothing listed.
 */
@Command(name = "divergences", mixinStandardHelpOptions = true, resourceBundle = "i18n.cli-messages")
final class DivergencesCommand implements Callable<Integer>, Spoken {
   @Option(names = "--api", paramLabel = "<name>:<version>", descriptionKey = "option.api")
   String api;

   @Mixin
   InstanceOptions instance = new InstanceOptions();

   private final PrintStream output;
   private final Environment environment;
   private Messages messages;

   DivergencesCommand(PrintStream output, Environment environment) {
      this.output = output;
      this.environment = environment;
      this.messages = new Messages(environment.language(null));
   }

   @Override
   public Integer call() {
      messages = new Messages(environment.language(instance.language));
      ApiFilter filter = ApiFilter.of(api);
      JsonNode list = FoundryConnection.of(environment, instance, messages).divergences();
      List<JsonNode> apis = nodes(list.path("apis")).stream().filter(filter::admits).toList();
      int divergences = apis.stream().mapToInt(this::print).sum();
      list.path("unreached")
            .forEach(unreached -> output.println(messages.text("divergences.unreached", unreached.asText())));
      if (divergences == 0 && !list.path("unreached").isEmpty()) {
         output.println(messages.text("divergences.unchecked"));
         return ExitCode.GENERATION_IMPOSSIBLE;
      }
      if (divergences == 0) {
         output.println(messages.text("divergences.none"));
         return ExitCode.VALID;
      }
      output.println(messages.text("divergences.summary", divergences));
      return ExitCode.DIVERGENCE_FOUND;
   }

   @Override
   public Messages messages() {
      return messages;
   }

   private int print(JsonNode found) {
      output.println(messages.text("divergences.api", found.path("apiName").asText(), found.path("apiVersion").asText(),
            found.path("source").asText(), found.path("artifact").asText()));
      return nodes(found.path("operations")).stream().mapToInt(this::operation).sum();
   }

   private int operation(JsonNode operation) {
      output.println(messages.text("divergences.operation", operation.path("operation").asText(),
            operation.path("calls").asInt(), operation.path("impact").asText()));
      List<JsonNode> listed = nodes(operation.path("divergences"));
      listed.forEach(divergence -> output.println(messages.text("divergences.line", divergence.path("part").asText(),
            divergence.path("location").asText(), divergence.path("field").asText(), divergence.path("rule").asText(),
            divergence.path("impact").asText(), divergence.path("level").asText(), divergence.path("calls").asInt(),
            divergence.path("of").asInt())));
      int unlisted = operation.path("unlisted").asInt();
      if (unlisted > 0) {
         output.println(messages.text("divergences.unlisted", unlisted));
      }
      return listed.size() + unlisted;
   }

   private static List<JsonNode> nodes(JsonNode array) {
      return StreamSupport.stream(array.spliterator(), false).toList();
   }

   /** Every API, or the one named {@code <name>:<version>}. */
   private record ApiFilter(String name, String version) {
      static ApiFilter of(String api) {
         if (api == null) {
            return new ApiFilter(null, null);
         }
         int colon = api.lastIndexOf(':');
         if (colon <= 0 || colon == api.length() - 1) {
            throw new UsageRefused("usage.api", api);
         }
         return new ApiFilter(api.substring(0, colon), api.substring(colon + 1));
      }

      boolean admits(JsonNode found) {
         return name == null
               || name.equals(found.path("apiName").asText()) && version.equals(found.path("apiVersion").asText());
      }
   }
}
