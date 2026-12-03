package io.github.qa.foundry.domain.shared;

import java.util.Arrays;
import java.util.function.IntPredicate;
import java.util.regex.Pattern;

/**
 * The names git and the forges accept for a repository, a branch or a file
 * path, kept to the characters every forge reads alike: {@code /}-separated
 * segments of letters, digits, {@code .}, {@code _} and {@code -}, none
 * starting with {@code .} (so never {@code .} nor {@code ..}), holding
 * {@code ..}, nor ending with {@code .} or {@code .lock}. Shared kernel.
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
      named(text, count -> count >= least);
   }

   /**
    * Refuses, with {@link RepositoryLocationInvalid}, a text that is not exactly
    * that many segments of git names.
    */
   public static void exactly(String text, int count) {
      named(text, segments -> segments == count);
   }

   /**
    * Refuses, with {@link RepositoryLocationInvalid}, a text that is not between
    * that least and that most segments of git names.
    */
   public static void between(String text, int least, int most) {
      named(text, count -> count >= least && count <= most);
   }

   private static void named(String text, IntPredicate counted) {
      String[] segments = String.valueOf(text).split("/", -1);
      boolean named = text != null && counted.test(segments.length)
            && Arrays.stream(segments).allMatch(segment -> SEGMENT.matcher(segment).matches());
      if (!named) {
         throw new RepositoryLocationInvalid(String.valueOf(text));
      }
   }
}
