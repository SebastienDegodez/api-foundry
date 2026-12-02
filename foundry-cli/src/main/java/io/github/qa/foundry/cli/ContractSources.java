package io.github.qa.foundry.cli;

import io.github.qa.foundry.application.design.query.RetrieveImportedContractHandler;
import io.github.qa.foundry.domain.shared.ApiIdentity;
import java.nio.file.Path;
import java.util.function.Supplier;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Reads the value of {@code --contract}: {@code microcks:<API name>:<version>}
 * for an API imported in Microcks, any other {@code <scheme>:} refused as not
 * supported (a repository source, {@code git:}, comes with its connector), a
 * file path otherwise (a one-letter drive such as {@code C:} is a path).
 */
final class ContractSources {
   private static final Pattern SCHEME = Pattern.compile("([a-zA-Z][a-zA-Z0-9+.-]+):(.*)", Pattern.DOTALL);
   private static final String MICROCKS = "microcks";

   private ContractSources() {
   }

   static ContractSource of(String value, Supplier<RetrieveImportedContractHandler> microcks) {
      Matcher scheme = SCHEME.matcher(value);
      if (!scheme.matches()) {
         return new FileContractSource(Path.of(value));
      }
      if (!MICROCKS.equals(scheme.group(1))) {
         throw new UsageRefused("usage.source-not-supported", scheme.group(1));
      }
      return new MicrocksContractSource(api(scheme.group(2)), microcks.get());
   }

   private static ApiIdentity api(String nameAndVersion) {
      int separator = nameAndVersion.lastIndexOf(':');
      if (separator < 1 || separator == nameAndVersion.length() - 1) {
         throw new UsageRefused("usage.microcks-api", nameAndVersion);
      }
      return ApiIdentity.of(nameAndVersion.substring(0, separator), nameAndVersion.substring(separator + 1));
   }
}
