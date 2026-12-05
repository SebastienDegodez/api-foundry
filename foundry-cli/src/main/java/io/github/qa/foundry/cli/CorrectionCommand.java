package io.github.qa.foundry.cli;

import com.fasterxml.jackson.databind.JsonNode;
import io.github.qa.foundry.infrastructure.foundry.FoundryInstance;
import java.io.PrintStream;
import java.util.concurrent.Callable;
import picocli.CommandLine.Command;
import picocli.CommandLine.Mixin;
import picocli.CommandLine.Option;

/**
 * {@code foundry correction --contract <key>}: the corrected version of an
 * audited contract, as zone 4 of the Audit screen previews it (E1.9, E1.15,
 * E5.4): what is corrected, the patch's size, its target and its checks;
 * {@code --open} then opens its pull request, holding the patch just previewed
 * (its digest). Exits {@code 2} when its checks fail, {@code 1} when Foundry
 * refuses (a secondary source, a correction changed since).
 */
@Command(name = "correction", mixinStandardHelpOptions = true, resourceBundle = "i18n.cli-messages")
final class CorrectionCommand implements Callable<Integer>, Spoken {
   @Option(names = "--contract", required = true, paramLabel = "<key>", descriptionKey = "option.audited-contract")
   String contract;

   @Option(names = "--open", descriptionKey = "option.open")
   boolean open;

   @Mixin
   InstanceOptions instance = new InstanceOptions();

   private final PrintStream output;
   private final Environment environment;
   private Messages messages;

   CorrectionCommand(PrintStream output, Environment environment) {
      this.output = output;
      this.environment = environment;
      this.messages = new Messages(environment.language(null));
   }

   @Override
   public Integer call() {
      messages = new Messages(environment.language(instance.language));
      FoundryInstance foundry = FoundryConnection.of(environment, instance, messages);
      JsonNode preview = foundry.correction(contract);
      output.println(messages.text("correction.heading", preview.path("contract").asText(),
            preview.path("apiName").asText(), preview.path("apiVersion").asText(), preview.path("corrected").asLong(),
            preview.path("addedLines").asInt(), preview.path("removedLines").asInt()));
      preview.path("corrections")
            .forEach(correction -> output.println(messages.text("correction.finding",
                  correction.path("outcome").asText(), correction.path("rule").asText(),
                  correction.path("site").asText(), correction.path("line").asInt())));
      JsonNode target = preview.path("target");
      output.println(
            messages.text("correction.target", target.path("forge").asText(), target.path("repository").asText(),
                  target.path("base").asText(), preview.path("branch").asText(), preview.path("title").asText()));
      output.println(messages.text("checks.heading"));
      new CheckLines(messages, output).print(preview.path("checks"));
      if (!preview.path("deliverable").asBoolean()) {
         output.println(messages.text("correction.blocked"));
         return ExitCode.CHECK_FAILED;
      }
      if (!open) {
         output.println(messages.text("correction.next", contract));
         return ExitCode.VALID;
      }
      JsonNode opened = foundry.openCorrection(contract, preview.path("digest").asText());
      output.println(messages.text("pr.opened", opened.path("address").asText(), opened.path("branch").asText()));
      return ExitCode.VALID;
   }

   @Override
   public Messages messages() {
      return messages;
   }
}
