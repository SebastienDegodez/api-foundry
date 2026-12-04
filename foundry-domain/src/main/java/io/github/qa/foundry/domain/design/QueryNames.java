package io.github.qa.foundry.domain.design;

import java.util.LinkedHashSet;
import java.util.List;
import java.util.SequencedSet;

/**
 * The distinct names of a query, in the order they appear, read once pair by
 * pair without any expression (§11 Données): at most {@value #READ} per call,
 * each name past them counted unread; a name is percent-decoded leniently, but
 * a raw name longer than {@value #LONGEST_RAW} characters is kept as written.
 * Values are never decoded nor kept.
 */
record QueryNames(List<String> names, int unread) {
   static final int READ = 64;
   static final int LONGEST_RAW = 384;
   private static final char PAIRS = '&';
   private static final String EQUALS = "=";

   QueryNames {
      names = List.copyOf(names);
   }

   static QueryNames of(String query) {
      SequencedSet<String> names = new LinkedHashSet<>();
      int unread = 0;
      int start = 0;
      while (start <= query.length()) {
         int end = end(query, start);
         unread += unread(name(query.substring(start, end)), names);
         start = end + 1;
      }
      return new QueryNames(List.copyOf(names), unread);
   }

   private static int end(String query, int start) {
      int end = query.indexOf(PAIRS, start);
      return end < 0 ? query.length() : end;
   }

   private static String name(String pair) {
      String raw = pair.split(EQUALS, 2)[0];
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
