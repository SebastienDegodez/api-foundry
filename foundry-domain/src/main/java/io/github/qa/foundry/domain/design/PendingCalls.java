package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The calls a consolidated document leaves out: those whose pattern is still to
 * confirm, and how many others went beyond the operations it holds.
 */
public record PendingCalls(List<PatternToConfirm> toConfirm, int leftOut) {
   public PendingCalls {
      toConfirm = List.copyOf(toConfirm);
   }
}
