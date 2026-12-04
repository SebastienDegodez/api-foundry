package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.List;

/**
 * A generated document as one line per scalar, its keys joined by
 * {@code ' > '}, the index of a sequence element in brackets.
 */
final class FlatDocument {
   private FlatDocument() {
   }

   static List<String> lines(DocumentNode document) {
      List<String> lines = new ArrayList<>();
      flatten("", document, lines);
      return lines;
   }

   /** The lines under that prefix, the prefix taken off. */
   static List<String> under(DocumentNode document, String prefix) {
      return lines(document).stream().filter(line -> line.startsWith(prefix))
            .map(line -> line.substring(prefix.length())).toList();
   }

   private static void flatten(String at, DocumentNode node, List<String> lines) {
      switch (node) {
         case DocumentMapping mapping -> {
            if (mapping.entries().isEmpty()) {
               lines.add(at + ": {}");
            }
            mapping.entries().forEach((key, value) -> flatten(at.isEmpty() ? key : at + " > " + key, value, lines));
         }
         case DocumentSequence sequence -> {
            for (int index = 0; index < sequence.elements().size(); index++) {
               flatten(at + "[" + index + "]", sequence.elements().get(index), lines);
            }
         }
         case DocumentText text -> lines.add(at + ": " + text.value());
         case DocumentNumber number -> lines.add(at + ": " + number.value());
         case DocumentFlag flag -> lines.add(at + ": " + flag.value());
      }
   }
}
