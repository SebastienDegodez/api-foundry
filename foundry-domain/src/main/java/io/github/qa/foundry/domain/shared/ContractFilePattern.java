package io.github.qa.foundry.domain.shared;

import java.nio.file.FileSystems;
import java.nio.file.Path;
import java.nio.file.PathMatcher;
import java.util.regex.PatternSyntaxException;

/**
 * The files of a repository that hold its contracts, as a glob
 * ({@code **}{@code /openapi.{yaml,json}}) (E5.6). Shared kernel: Team context
 * records it at the first launch, Test design finds the contract files with it.
 * Refused with {@link ContractFilePatternInvalid} when blank or not a glob. A
 * leading {@code **}{@code /} also matches the repository's root folder.
 */
public record ContractFilePattern(String value) {
   public ContractFilePattern {
      if (value == null || value.isBlank()) {
         throw new ContractFilePatternInvalid(String.valueOf(value));
      }
      glob(value);
   }

   /**
    * Whether this repository path ({@code orders/openapi.yaml}) is one of the
    * contract files.
    */
   public boolean matches(String path) {
      PathMatcher glob = glob(value);
      return glob.matches(Path.of(path)) || glob.matches(Path.of("/" + path));
   }

   private static PathMatcher glob(String pattern) {
      try {
         return FileSystems.getDefault().getPathMatcher("glob:" + pattern);
      } catch (PatternSyntaxException notAGlob) {
         throw new ContractFilePatternInvalid(pattern);
      }
   }
}
