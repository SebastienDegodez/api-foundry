package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * Rank 1 of PRD §9, the contract: the value an enclosing declared example gives
 * the field, then the schema's example, then its first enumerated value.
 */
final class ContractValues implements ValueSource {
   @Override
   public ValueRank rank() {
      return ValueRank.CONTRACT;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      return field.enclosing().or(() -> field.schema().declared().first())
            .map(value -> new ResolvedValue(value, ValueOrigin.contract()));
   }
}
