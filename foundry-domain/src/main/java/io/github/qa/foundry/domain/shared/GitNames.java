package io.github.qa.foundry.domain.shared;

import java.util.Arrays;
import java.util.regex.Pattern;

/**
 * The names git and the forges accept for a repository, a branch or a file
 * path, kept to the characters every forge reads alike: {@code /}-separated
 * segments of letters, digits, {@code .}, {@code _} and {@code -}, none
 * starting with {@code .} (so never {@code .} nor {@code ..}) nor ending with
 * {@code .lock}. Shared kernel.
 */
public final class GitNames {
   private static final Pattern SEGMENT = Pattern.compile("(?!\\.)(?!.*\\.\\.)[A-Za-z0-9._-]+(?<!\\.)(?<!\\.lock)");

   private GitNames() {
   }

   /**
    * Refuses, with {@link RepositoryLocationInvalid}, a text that is not at least
    * that many segments of git names.
    */
   public static void segments(String text, int least) {
      String[] segments = String.valueOf(text).split("/", -1);
      boolean named = text != null && segments.length >= least
            && Arrays.stream(segments).allMatch(segment -> SEGMENT.matcher(segment).matches());
      if (!named) {
         throw new RepositoryLocationInvalid(String.valueOf(text));
      }
   }
}
