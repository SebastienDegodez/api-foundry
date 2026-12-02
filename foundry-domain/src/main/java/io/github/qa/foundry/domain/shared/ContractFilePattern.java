package io.github.qa.foundry.domain.shared;

import java.util.List;

/**
 * The files of a repository that hold its contracts, as a glob
 * ({@code **}{@code /openapi.{yaml,json}}) (E5.6). Shared kernel: Team context
 * records it at the first launch, Test design finds the contract files with it.
 * Refused with {@link ContractFilePatternInvalid} when blank, longer than
 * {@value #MAXIMUM_LENGTH} characters, holding more than
 * {@value #MAXIMUM_WILDCARDS} wildcards ({@code * ? [ {}), standing for more
 * than {@value #MAXIMUM_ALTERNATIVES} globs once its groups are expanded, or
 * not a glob. Compiled once, into globs matched without backtracking, so a
 * pattern costs at most the length of a path times its own length (§11
 * Innocuité). A leading {@code **}{@code /} also matches the repository's root
 * folder.
 */
public final class ContractFilePattern {
   static final int MAXIMUM_LENGTH = 200;
   static final int MAXIMUM_WILDCARDS = 8;
   static final int MAXIMUM_ALTERNATIVES = 16;
   static final int MAXIMUM_PATH_LENGTH = 1024;

   private final String value;
   private final List<FileGlob> globs;

   public ContractFilePattern(String value) {
      if (value == null || value.isBlank() || value.length() > MAXIMUM_LENGTH || wildcards(value) > MAXIMUM_WILDCARDS) {
         throw new ContractFilePatternInvalid(String.valueOf(value));
      }
      this.value = value;
      this.globs = globs(value);
   }

   /** The pattern as written. */
   public String value() {
      return value;
   }

   /**
    * Whether this repository path ({@code orders/openapi.yaml}) is one of the
    * contract files; a path longer than {@value #MAXIMUM_PATH_LENGTH} characters
    * never is.
    */
   public boolean matches(String path) {
      return path.length() <= MAXIMUM_PATH_LENGTH
            && globs.stream().anyMatch(glob -> glob.matches(path) || glob.matches("/" + path));
   }

   @Override
   public boolean equals(Object other) {
      return other instanceof ContractFilePattern pattern && pattern.value.equals(value);
   }

   @Override
   public int hashCode() {
      return value.hashCode();
   }

   @Override
   public String toString() {
      return value;
   }

   private static long wildcards(String pattern) {
      return pattern.chars().filter(character -> "*?[{".indexOf(character) >= 0).count();
   }

   private static List<FileGlob> globs(String pattern) {
      try {
         return FileGlob.of(pattern, MAXIMUM_ALTERNATIVES);
      } catch (IllegalArgumentException notAGlob) {
         throw new ContractFilePatternInvalid(pattern);
      }
   }
}
