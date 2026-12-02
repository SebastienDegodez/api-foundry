package io.github.qa.foundry.cli;

import picocli.CommandLine.Option;

/**
 * The options of the Microcks source; each defaults to its FOUNDRY_* variable.
 */
final class MicrocksOptions {
   @Option(names = "--microcks-url", paramLabel = "<url>", descriptionKey = "option.microcks-url")
   String url;

   @Option(names = "--microcks-client-id", paramLabel = "<id>", descriptionKey = "option.microcks-client-id")
   String clientId;

   @Option(names = "--microcks-client-secret-file", paramLabel = "<file>", descriptionKey = "option.microcks-client-secret-file")
   String clientSecretFile;

   @Option(names = "--microcks-token-url", paramLabel = "<url>", descriptionKey = "option.microcks-token-url")
   String tokenUrl;
}
