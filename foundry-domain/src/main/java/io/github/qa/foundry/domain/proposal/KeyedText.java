package io.github.qa.foundry.domain.proposal;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Optional;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.stream.Stream;

/**
 * The text of a team folder file with each list item also written beside its
 * key, {@code key: item}, as the checks of E1.10 read a key and its value on
 * one line: a list under its key ({@code user.pwd:} then {@code - hunter2}) or
 * a flow list ({@code user.pwd: [hunter2]}) hides no credential.
 */
record KeyedText(String text) {
   private static final Pattern KEY = Pattern.compile("^\\s*([^\\s#\\-\\[{][^:#]*?)\\s*:\\s*(.*)$");
   private static final Pattern ITEM = Pattern.compile("^\\s*-\\s+(.*)$");
   private static final Pattern FLOW = Pattern.compile("^\\[(.*)]\\s*$");

   /** The text, then one {@code key: item} line per item. */
   String withItemsBesideTheirKeys() {
      List<String> keyed = new ArrayList<>();
      String key = "";
      for (String line : text.split("\\R")) {
         key = keyOf(line).orElse(key);
         keyed.addAll(items(key, line));
      }
      return text + "\n" + String.join("\n", keyed);
   }

   private static Optional<String> keyOf(String line) {
      return Optional.of(KEY.matcher(line)).filter(Matcher::matches).map(matched -> matched.group(1));
   }

   private static List<String> items(String key, String line) {
      Stream<String> listed = Stream.of(ITEM.matcher(line)).filter(Matcher::matches).map(item -> item.group(1));
      Stream<String> flow = Stream.of(KEY.matcher(line)).filter(Matcher::matches)
            .map(matched -> FLOW.matcher(matched.group(2))).filter(Matcher::matches)
            .flatMap(items -> Arrays.stream(items.group(1).split(",")));
      return Stream.concat(listed, flow).map(String::strip).filter(item -> !item.isEmpty())
            .map(item -> key + ": " + item).toList();
   }
}
