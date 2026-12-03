package io.github.qa.foundry.domain.contract;

import java.util.stream.IntStream;

/**
 * How far one spelling is from another (E1.9): the number of letters to insert,
 * remove or replace to go from one to the other ({@code Adress} is one letter
 * away from {@code Address}).
 */
public record SpellingDistance(String from, String to) {
   public int letters() {
      int[] previous = IntStream.rangeClosed(0, to.length()).toArray();
      for (int row = 1; row <= from.length(); row++) {
         previous = nextRow(previous, row);
      }
      return previous[to.length()];
   }

   private int[] nextRow(int[] previous, int row) {
      int[] current = new int[previous.length];
      current[0] = row;
      for (int column = 1; column < previous.length; column++) {
         current[column] = cell(previous, current, row, column);
      }
      return current;
   }

   private int cell(int[] previous, int[] current, int row, int column) {
      int replaced = previous[column - 1] + (from.charAt(row - 1) == to.charAt(column - 1) ? 0 : 1);
      return Math.min(replaced, Math.min(previous[column], current[column - 1]) + 1);
   }
}
