package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.SequencedSet;

/**
 * The distinct names of a query, in the order they appear, read once pair by
 * pair ({@link QueryPairs}, the one reading of a query) (§11 Données): at most
 * {@value #READ} per call, each name past them counted unread; a name is
 * percent-decoded leniently, but a raw name longer than {@value #LONGEST_RAW}
 * characters is kept as written. Values are never decoded nor kept.
 */
record QueryNames(List<String> names, int unread) {
   static final int READ = 64;
   static final int LONGEST_RAW = 384;

   QueryNames {
      names = List.copyOf(names);
   }

   static QueryNames of(String query) {
      SequencedSet<String> names = new LinkedHashSet<>();
      List<String> raw = new ArrayList<>();
      QueryPairs.forEach(query, (name, value) -> raw.add(name));
      int unread = raw.stream().mapToInt(name -> unread(name(name), names)).sum();
      return new QueryNames(List.copyOf(names), unread);
   }

   private static String name(String raw) {
      return raw.length() > LONGEST_RAW ? raw : PercentDecoding.query(raw);
   }

   /**
    * 1 when the name is new and past the names read, 0 otherwise; a new name is
    * kept while there is room.
    */
   private static int unread(String name, SequencedSet<String> names) {
      if (name.isBlank() || names.contains(name)) {
         return 0;
      }
      if (names.size() >= READ) {
         return 1;
      }
      names.add(name);
      return 0;
   }
}
