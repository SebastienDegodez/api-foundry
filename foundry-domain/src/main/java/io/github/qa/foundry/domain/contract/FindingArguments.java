package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * What a rule names in a finding ({@code #/components/schemas/Adress},
 * {@code orderId / order_id}), never text: the entry point fills the rule's
 * message with them (E1.21).
 */
public record FindingArguments(List<String> values) {
   public FindingArguments {
      values = List.copyOf(values);
   }

   public static FindingArguments none() {
      return new FindingArguments(List.of());
   }

   public static FindingArguments of(String value) {
      return new FindingArguments(List.of(value));
   }
}
