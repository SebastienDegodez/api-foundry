package io.github.qa.foundry.cli;

import com.fasterxml.jackson.databind.JsonNode;
import io.github.qa.foundry.infrastructure.foundry.FoundryInstance;
import java.io.IOException;
import java.io.PrintStream;
import java.io.UncheckedIOException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.concurrent.Callable;
import picocli.CommandLine.Command;
import picocli.CommandLine.Mixin;
import picocli.CommandLine.Option;

/**
 * {@code foundry workflows}: the Arazzo actions of the Workflows screen (E5.4)
 * through the same HTTP resources. {@code --from-traffic} builds the workflows
 * the traffic of the team space correlates for the contract (E3.1), prints each
 * one with its checks and writes the file of each workflow whose checks pass;
 * {@code --arazzo <file>} gives the steps of an existing Arazzo document their
 * examples (E3.8) and submits the proposal of the new ones. Exits {@code 2}
 * when the checks of a workflow fail, so it is not written.
 */
@Command(name = "workflows", mixinStandardHelpOptions = true, resourceBundle = "i18n.cli-messages")
final class WorkflowsCommand implements Callable<Integer>, Spoken {
   @Option(names = "--contract", required = true, paramLabel = "<file>", descriptionKey = "option.workflow-contract")
   Path contract;

   @Option(names = "--from-traffic", descriptionKey = "option.from-traffic")
   boolean fromTraffic;

   @Option(names = "--arazzo", paramLabel = "<file>", descriptionKey = "option.arazzo")
   Path arazzo;

   @Option(names = "--header", paramLabel = "<name>", descriptionKey = "option.header")
   String header;

   @Option(names = "--output-directory", paramLabel = "<directory>", descriptionKey = "option.output-directory")
   Path outputDirectory;

   @Mixin
   InstanceOptions instance = new InstanceOptions();

   private final PrintStream output;
   private final Environment environment;
   private Messages messages;

   WorkflowsCommand(PrintStream output, Environment environment) {
      this.output = output;
      this.environment = environment;
      this.messages = new Messages(environment.language(null));
   }

   @Override
   public Integer call() {
      messages = new Messages(environment.language(instance.language));
      if (fromTraffic == (arazzo != null)) {
         throw new UsageRefused("usage.workflows");
      }
      FoundryInstance foundry = FoundryConnection.of(environment, instance, messages);
      return fromTraffic ? fromTraffic(foundry) : examples(foundry);
   }

   @Override
   public Messages messages() {
      return messages;
   }

   private int fromTraffic(FoundryInstance foundry) {
      JsonNode preview = foundry.trafficWorkflows(contract, header);
      preview.path("workflows").path("workflows").forEach(found -> output.println(messages.text("workflows.workflow",
            found.path("workflow").path("workflowId").asText(), found.path("journey").path("correlation").asText(),
            found.path("journey").path("sessions").asInt(), found.path("workflow").path("steps").size())));
      if (preview.path("deliveries").isEmpty()) {
         output.println(messages.text("workflows.none"));
         return ExitCode.VALID;
      }
      int exitCode = ExitCode.VALID;
      for (JsonNode delivery : preview.path("deliveries")) {
         output.println(messages.text("checks.heading") + " · " + delivery.path("file").asText());
         new CheckLines(messages, output).print(delivery.path("checks"));
         if (delivery.path("checks").path("deliverable").asBoolean()) {
            write(delivery.path("file").asText(), foundry.trafficWorkflowFile(contract, header,
                  delivery.path("workflowId").asText(), delivery.path("digest").asText()));
         } else {
            output.println(messages.text("workflows.blocked", delivery.path("file").asText()));
            exitCode = ExitCode.CHECK_FAILED;
         }
      }
      return exitCode;
   }

   private int examples(FoundryInstance foundry) {
      JsonNode answer = foundry.arazzoExamples(contract, arazzo);
      answer.path("examples").path("workflows").forEach(workflow -> {
         output.println(messages.text("arazzo.workflow", workflow.path("workflowId").asText()));
         workflow.path("steps")
               .forEach(step -> output.println(messages.text("arazzo.step", step.path("position").asInt(),
                     step.path("stepId").asText(), step.path("operation").asText(), step.path("example").asText("—"),
                     step.path("reuse").asText(""))));
      });
      if (answer.path("proposal").path("proposalId").isTextual()) {
         output.println(messages.text("arazzo.proposal", answer.path("proposal").path("proposalId").asText()));
      } else {
         output.println(messages.text("arazzo.nothing"));
      }
      return ExitCode.VALID;
   }

   private void write(String file, String content) {
      Path directory = (outputDirectory == null ? Path.of("") : outputDirectory).toAbsolutePath().normalize();
      Path written = directory.resolve(file).normalize();
      if (!written.startsWith(directory) || written.equals(directory)) {
         throw new UsageRefused("usage.unsafe-file", file);
      }
      try {
         Files.createDirectories(written.toAbsolutePath().getParent());
         Files.writeString(written, content, StandardCharsets.UTF_8);
      } catch (IOException unwritable) {
         throw new UncheckedIOException(written.toString(), unwritable);
      }
      output.println(messages.text("report.written", written));
   }
}
