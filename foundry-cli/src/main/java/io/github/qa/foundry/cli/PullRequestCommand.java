package io.github.qa.foundry.cli;

import com.fasterxml.jackson.databind.JsonNode;
import java.io.PrintStream;
import java.util.concurrent.Callable;
import picocli.CommandLine.Command;
import picocli.CommandLine.Mixin;
import picocli.CommandLine.Option;

/**
 * {@code foundry pr --proposal <id> --repository <name>}: opens the pull
 * request of a proposal onto a base branch of a repository (E1.5, E5.4),
 * through the HTTP resource the delivery preview calls, so with the same
 * approval, checks and reviewed description. Exits {@code 2} when a check
 * blocks the delivery, {@code 1} on any other refusal.
 */
@Command(name = "pr", mixinStandardHelpOptions = true, resourceBundle = "i18n.cli-messages")
final class PullRequestCommand implements Callable<Integer>, Spoken {
   @Option(names = "--proposal", required = true, paramLabel = "<id>", descriptionKey = "option.proposal")
   String proposal;

   @Option(names = "--repository", required = true, paramLabel = "<name>", descriptionKey = "option.repository")
   String repository;

   @Option(names = "--base", defaultValue = "main", paramLabel = "<branch>", descriptionKey = "option.base")
   String base;

   @Option(names = "--forge", defaultValue = "github", paramLabel = "github|azure-devops", descriptionKey = "option.forge")
   String forge;

   @Mixin
   InstanceOptions instance = new InstanceOptions();

   private final PrintStream output;
   private final Environment environment;
   private Messages messages;

   PullRequestCommand(PrintStream output, Environment environment) {
      this.output = output;
      this.environment = environment;
      this.messages = new Messages(environment.language(null));
   }

   @Override
   public Integer call() {
      messages = new Messages(environment.language(instance.language));
      JsonNode opened = FoundryConnection.of(environment, instance, messages).openPullRequest(proposal, forge,
            repository, base);
      output.println(messages.text("pr.opened", opened.path("address").asText(), opened.path("branch").asText()));
      return ExitCode.VALID;
   }

   @Override
   public Messages messages() {
      return messages;
   }
}
