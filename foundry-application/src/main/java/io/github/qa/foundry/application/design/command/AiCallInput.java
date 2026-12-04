package io.github.qa.foundry.application.design.command;

import io.github.qa.foundry.application.design.port.AskedField;
import java.util.List;
import java.util.stream.Collectors;

/**
 * The input of an AI call as its journal keeps it (§11 Audit): one line per gap
 * asked, {@code <operation> <path> (<field name>)}, at most {@value #LINES}
 * lines then {@code … and <n> more}, at most {@value #LONGEST} characters. Only
 * what locates a gap, never a value nor its schema.
 */
final class AiCallInput {
   static final int LINES = 20;
   static final int LONGEST = 2000;

   private AiCallInput() {
   }

   static String of(List<AskedField> asked) {
      String lines = asked.stream().limit(LINES)
            .map(field -> field.operation() + " " + field.path() + " (" + field.name() + ")")
            .collect(Collectors.joining("\n"));
      return bounded(lines + more(asked.size()));
   }

   private static String more(int asked) {
      if (asked <= LINES) {
         return "";
      }
      return "\n… and " + (asked - LINES) + " more";
   }

   private static String bounded(String input) {
      if (input.length() <= LONGEST) {
         return input;
      }
      return input.substring(0, LONGEST - 1) + "…";
   }
}
