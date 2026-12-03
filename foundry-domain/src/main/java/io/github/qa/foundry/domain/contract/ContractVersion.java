package io.github.qa.foundry.domain.contract;

import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.regex.Pattern;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * The version a contract gives itself, as written in {@code info.version}
 * (E1.14). Numbered when it is one to three numbers separated by dots: its next
 * version keeps its numbering ({@code 1.3} → {@code 2.0}, {@code 1.3.0} →
 * {@code 1.4.0}), and a patch has three numbers ({@code 1.3} → {@code 1.3.1}).
 * A version that is not numbered ({@code v1}, {@code 1.3.0-beta}) has no next
 * version.
 */
public record ContractVersion(String text) {
   private static final Pattern NUMBERED = Pattern.compile("\\d{1,9}(\\.\\d{1,9}){0,2}");

   public ContractVersion {
      if (text == null) {
         throw new IllegalArgumentException("A contract version is empty, never absent");
      }
   }

   /** The next version this bump calls for, when this one is numbered. */
   public Optional<ContractVersion> next(VersionBump bump) {
      return Optional.of(text).filter(written -> NUMBERED.matcher(written).matches())
            .map(written -> bumped(numbers(written), bump));
   }

   private static ContractVersion bumped(List<Integer> numbers, VersionBump bump) {
      int length = Math.max(numbers.size(), bump.position() + 1);
      return new ContractVersion(IntStream.range(0, length).mapToObj(at -> number(numbers, bump.position(), at))
            .map(String::valueOf).collect(Collectors.joining(".")));
   }

   private static int number(List<Integer> numbers, int bumped, int at) {
      if (at > bumped) {
         return 0;
      }
      int written = numbers.stream().skip(at).findFirst().orElse(0);
      if (at == bumped) {
         return written + 1;
      }
      return written;
   }

   private static List<Integer> numbers(String written) {
      return Arrays.stream(written.split("\\.")).map(Integer::valueOf).toList();
   }
}
