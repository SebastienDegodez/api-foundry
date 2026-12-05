package io.github.qa.foundry.cli;

import picocli.CommandLine.Option;

/**
 * The options of every command that works on the shared Foundry instance
 * (E5.4): its address, the team space and the person's language.
 */
final class InstanceOptions {
   @Option(names = "--foundry-url", paramLabel = "<url>", descriptionKey = "option.foundry-url")
   String foundryUrl;

   @Option(names = "--team-space-id", paramLabel = "<id>", descriptionKey = "option.team-space-id")
   String teamSpace;

   @Option(names = {"--language", "--lang"}, paramLabel = "fr|en", descriptionKey = "option.review-language")
   String language;
}
