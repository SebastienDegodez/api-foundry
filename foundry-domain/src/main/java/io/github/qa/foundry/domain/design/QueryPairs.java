package io.github.qa.foundry.domain.design;

import java.util.function.BiConsumer;

/**
 * The one reading of an observed query (§11 Données): its pairs, scanned once
 * by their separator without any expression, each raw name and raw value as
 * written, an empty pair skipped; what is decoded, and whether a value is read
 * at all, is its reader's choice.
 */
final class QueryPairs {
   private static final char PAIRS = '&';
   private static final char EQUALS = '=';

   private QueryPairs() {
   }

   static void forEach(String query, BiConsumer<String, String> reader) {
      int start = 0;
      while (start >= 0) {
         int end = query.indexOf(PAIRS, start);
         read(end < 0 ? query.substring(start) : query.substring(start, end), reader);
         start = end < 0 ? end : end + 1;
      }
   }

   private static void read(String pair, BiConsumer<String, String> reader) {
      if (pair.isEmpty()) {
         return;
      }
      int equals = pair.indexOf(EQUALS);
      if (equals < 0) {
         reader.accept(pair, "");
         return;
      }
      reader.accept(pair.substring(0, equals), pair.substring(equals + 1));
   }
}
