package io.github.qa.foundry.cli;

import picocli.CommandLine.Option;

/**
 * The options every {@code foundry review} command shares: the proposal, the
 * Foundry instance holding it, the team space and the person's language.
 */
final class ReviewOptions {
   @Option(names = "--proposal", required = true, paramLabel = "<id>", descriptionKey = "option.proposal")
   String proposal;

   @Option(names = "--foundry-url", paramLabel = "<url>", descriptionKey = "option.foundry-url")
   String foundryUrl;

   @Option(names = "--team-space-id", paramLabel = "<id>", descriptionKey = "option.team-space-id")
   String teamSpace;

   @Option(names = {"--language", "--lang"}, paramLabel = "fr|en", descriptionKey = "option.review-language")
   String language;
}
