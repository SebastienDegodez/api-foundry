package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.SequencedMap;

/**
 * The rows of a scenario's {@code Examples} tables, in file order, each a map
 * from column to cell text; none for a plain scenario (E1.3).
 */
public final class ScenarioRows {
   private final List<SequencedMap<String, String>> rows;

   public ScenarioRows(List<? extends SequencedMap<String, String>> rows) {
      this.rows = rows.stream()
            .<SequencedMap<String, String>>map(row -> Collections.unmodifiableSequencedMap(new LinkedHashMap<>(row)))
            .toList();
   }

   public static ScenarioRows none() {
      return new ScenarioRows(List.of());
   }

   List<SequencedMap<String, String>> rows() {
      return rows;
   }

   @Override
   public boolean equals(Object other) {
      return other instanceof ScenarioRows that && rows.equals(that.rows);
   }

   @Override
   public int hashCode() {
      return rows.hashCode();
   }

   @Override
   public String toString() {
      return rows.toString();
   }
}
