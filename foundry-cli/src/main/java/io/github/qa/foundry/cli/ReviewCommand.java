package io.github.qa.foundry.cli;

import com.fasterxml.jackson.databind.JsonNode;
import io.github.qa.foundry.infrastructure.foundry.FoundryInstance;
import io.github.qa.foundry.infrastructure.foundry.FoundryRefused;
import java.io.IOException;
import java.io.PrintStream;
import java.io.UncheckedIOException;
import java.nio.file.Files;
import java.nio.file.Path;
import java.util.HashMap;
import java.util.List;
import java.util.Locale;
import java.util.Map;
import java.util.Optional;
import java.util.stream.StreamSupport;
import picocli.CommandLine.Command;
import picocli.CommandLine.Mixin;
import picocli.CommandLine.Model.CommandSpec;
import picocli.CommandLine.Option;
import picocli.CommandLine.ParameterException;
import picocli.CommandLine.Spec;

/**
 * {@code foundry review}: every action of the Review screen and of the delivery
 * preview as a command (E5.4), on a proposal of the shared Foundry instance
 * ({@code --foundry-url}, else {@code FOUNDRY_URL}; the person's bearer token
 * in {@code FOUNDRY_TOKEN}). Each command calls the HTTP resource the screen
 * calls, so it runs the same use case and journals the same decision. An item
 * is its number in the proposal, as {@code foundry review list} and the screen
 * show it. It translates options into requests and holds no business rule.
 */
@Command(name = "review", mixinStandardHelpOptions = true, resourceBundle = "i18n.cli-messages")
final class ReviewCommand implements Runnable {
   @Spec
   CommandSpec spec;

   private final PrintStream output;
   private final Environment environment;
   private Messages messages;

   ReviewCommand(PrintStream output, Environment environment) {
      this.output = output;
      this.environment = environment;
      this.messages = new Messages(environment.language(null));
   }

   @Override
   public void run() {
      throw new ParameterException(spec.commandLine(),
            "Missing command: list, accept, correct, reject, approve, download, describe or preview");
   }

   /** The person's language: {@code --language}, else {@code LANG}. */
   Messages messages() {
      return messages;
   }

   @Command(name = "list", mixinStandardHelpOptions = true)
   int list(@Mixin ReviewOptions options) {
      JsonNode proposal = instance(options).proposal(options.proposal);
      output.println(messages.text("review.heading", proposal.path("proposalId").asText(),
            proposal.path("apiName").asText(), proposal.path("apiVersion").asText()));
      if (proposal.path("thresholdInvalid").asBoolean()) {
         output.println(messages.text("review.thresholdInvalid", proposal.path("threshold").asText()));
      }
      List<JsonNode> items = items(proposal);
      for (int index = 0; index < items.size(); index++) {
         output.println(line(index + 1, items.get(index)));
      }
      output.println(summary(items));
      automaticMerge(instance(options), options.proposal).ifPresent(output::println);
      return ExitCode.VALID;
   }

   @Command(name = "accept", mixinStandardHelpOptions = true)
   int accept(@Mixin ReviewOptions options,
         @Option(names = "--item", required = true, paramLabel = "<number>", descriptionKey = "option.item") int item) {
      return decide(options, item, "accept", Map.of());
   }

   @Command(name = "correct", mixinStandardHelpOptions = true)
   int correct(@Mixin ReviewOptions options,
         @Option(names = "--item", required = true, paramLabel = "<number>", descriptionKey = "option.item") int item,
         @Option(names = "--path", required = true, paramLabel = "<path>", descriptionKey = "option.path") String path,
         @Option(names = "--value", required = true, paramLabel = "<json>", descriptionKey = "option.value") String value) {
      return decide(options, item, "correct", Map.of("path", path, "value", value));
   }

   @Command(name = "reject", mixinStandardHelpOptions = true)
   int reject(@Mixin ReviewOptions options,
         @Option(names = "--item", required = true, paramLabel = "<number>", descriptionKey = "option.item") int item,
         @Option(names = "--reason", required = true, paramLabel = "<text>", descriptionKey = "option.reason") String reason) {
      if (reason.isBlank()) {
         throw new UsageRefused("usage.reason");
      }
      return decide(options, item, "reject", Map.of("reason", reason));
   }

   @Command(name = "approve", mixinStandardHelpOptions = true)
   int approve(@Mixin ReviewOptions options) {
      JsonNode proposal = instance(options).approve(options.proposal);
      output.println(messages.text("review.approved", proposal.path("proposalId").asText()));
      return ExitCode.VALID;
   }

   @Command(name = "download", mixinStandardHelpOptions = true)
   int download(@Mixin ReviewOptions options,
         @Option(names = "--output", paramLabel = "<file>", descriptionKey = "option.output") Path file) {
      byte[] archive = instance(options).archive(options.proposal);
      Path written = Optional.ofNullable(file).orElse(Path.of(options.proposal + ".zip"));
      try {
         Files.write(written, archive);
      } catch (IOException unwritable) {
         throw new UncheckedIOException(written.toString(), unwritable);
      }
      output.println(messages.text("report.written", written));
      return ExitCode.VALID;
   }

   @Command(name = "describe", mixinStandardHelpOptions = true)
   int describe(@Mixin ReviewOptions options,
         @Option(names = "--title", paramLabel = "<text>", descriptionKey = "option.title") String title,
         @Option(names = "--body-file", paramLabel = "<file>", descriptionKey = "option.body-file") Path bodyFile) {
      FoundryInstance instance = instance(options);
      JsonNode description = title == null && bodyFile == null
            ? instance.description(options.proposal)
            : instance.describe(options.proposal, titleOr(title, instance, options), body(bodyFile, instance, options));
      output.println(description.path("title").asText());
      output.println();
      output.println(description.path("body").asText());
      return ExitCode.VALID;
   }

   @Command(name = "preview", mixinStandardHelpOptions = true)
   int preview(@Mixin ReviewOptions options) {
      FoundryInstance instance = instance(options);
      JsonNode preview = instance.preview(options.proposal);
      output.println(messages.text("preview.files"));
      preview.path("files").forEach(file -> output.println(messages.text("preview.file", file.path("path").asText(),
            file.path("addedLines").asInt(), file.path("removedLines").asInt())));
      output.println(messages.text("preview.changes"));
      preview.path("changes").forEach(change -> output.println(messages.text("preview.change",
            change.path("operation").asText(), change.path("itemName").asText(), change.path("reason").asText())));
      JsonNode verdict = instance.checks(options.proposal);
      output.println(messages.text("checks.heading"));
      verdict.path("checks").forEach(
            check -> output.println(messages.text("check.line", messages.text("check." + check.path("check").asText()),
                  messages.text("outcome." + check.path("outcome").asText().toLowerCase(Locale.ROOT)))));
      return ExitCode.VALID;
   }

   private int decide(ReviewOptions options, int number, String decision, Map<String, String> details) {
      FoundryInstance instance = instance(options);
      JsonNode item = item(instance.proposal(options.proposal), number, options.proposal);
      Map<String, String> body = new HashMap<>(details);
      body.put("operation", item.path("operation").asText());
      body.put("itemName", item.path("itemName").asText());
      JsonNode decided = item(instance.decide(options.proposal, decision, body), number, options.proposal);
      output.println(line(number, decided));
      return ExitCode.VALID;
   }

   private FoundryInstance instance(ReviewOptions options) {
      messages = new Messages(environment.language(options.language));
      String address = environment.value(options.foundryUrl, "FOUNDRY_URL")
            .orElseThrow(() -> new UsageRefused("usage.foundry-url"));
      Optional<String> token = environment.value(null, "FOUNDRY_TOKEN").filter(text -> !text.isBlank());
      try {
         return FoundryInstance.at(HttpAddress.of("--foundry-url", address), token,
               environment.value(options.teamSpace, "FOUNDRY_TEAM_SPACE"), messages.language().tag());
      } catch (IllegalArgumentException insecure) {
         throw new UsageRefused("usage.foundry-url-insecure", address);
      }
   }

   private static List<JsonNode> items(JsonNode proposal) {
      return StreamSupport.stream(proposal.path("items").spliterator(), false).toList();
   }

   private static JsonNode item(JsonNode proposal, int number, String proposalId) {
      List<JsonNode> items = items(proposal);
      if (number < 1 || number > items.size()) {
         throw new UsageRefused("usage.item", number, proposalId, items.size());
      }
      return items.get(number - 1);
   }

   private String line(int number, JsonNode item) {
      return messages.text("review.item", number, messages.text("decision." + item.path("decision").asText()),
            item.path("operation").asText(), item.path("itemName").asText(), item.path("technique").asText(),
            score(item.path("confidence")));
   }

   /**
    * The item's confidence score, marked when below the team's threshold (E4.3); a
    * dash for an item without score or a Foundry that gives none.
    */
   private String score(JsonNode confidence) {
      if (!confidence.path("score").isTextual()) {
         return "—";
      }
      String score = confidence.path("score").asText();
      return confidence.path("belowThreshold").asBoolean() ? messages.text("review.score.below", score) : score;
   }

   private String summary(List<JsonNode> items) {
      String summary = messages.text("review.summary",
            count(items, "accepted") + count(items, "automatically_accepted"), count(items, "rejected"),
            count(items, "pending"));
      long withdrawn = count(items, "withdrawn");
      return withdrawn == 0 ? summary : summary + messages.text("review.summary.withdrawn", withdrawn);
   }

   /**
    * Where the automatic merge of the proposal's pull request stands (E4.3), once
    * Foundry took it; nothing before, nor from a Foundry that does not tell it.
    */
   private Optional<String> automaticMerge(FoundryInstance instance, String proposalId) {
      try {
         JsonNode merge = instance.automaticMerge(proposalId);
         String state = merge.path("state").asText("none");
         return Optional.of(state).filter(taken -> !"none".equals(taken))
               .map(taken -> messages.text("review.merge." + taken, merge.path("address").asText(""),
                     merge.path("detail").asText(""), merge.path("cause").asText("")));
      } catch (FoundryRefused older) {
         return Optional.empty();
      }
   }

   private static long count(List<JsonNode> items, String decision) {
      return items.stream().filter(item -> decision.equals(item.path("decision").asText())).count();
   }

   private static String titleOr(String title, FoundryInstance instance, ReviewOptions options) {
      return Optional.ofNullable(title).orElseGet(() -> instance.description(options.proposal).path("title").asText());
   }

   private static String body(Path file, FoundryInstance instance, ReviewOptions options) {
      if (file == null) {
         return instance.description(options.proposal).path("body").asText();
      }
      try {
         return Files.readString(file);
      } catch (IOException unreadable) {
         throw new UncheckedIOException(file.toString(), unreadable);
      }
   }
}
