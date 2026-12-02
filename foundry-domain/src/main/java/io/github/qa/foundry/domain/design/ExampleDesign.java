package io.github.qa.foundry.domain.design;

import java.util.List;

/**
 * The outcome of one design of a contract: its examples and its notices, in
 * contract order.
 */
public record ExampleDesign(ExampleSet examples, List<DesignNotice> notices) {
   public ExampleDesign {
      notices = List.copyOf(notices);
   }
}
