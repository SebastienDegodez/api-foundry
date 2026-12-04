package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.Optional;
import java.util.SequencedMap;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import io.github.qa.foundry.domain.shared.OperationKey;

/**
 * The values a step of an existing Arazzo sets on its example (E3.8): the
 * identifiers the earlier steps propagate and the values its criteria ask, each
 * on the scalar field of the same normalized name, written against the field's
 * schema, at the rank of a technique, origin {@code arazzo <expression>}; a
 * value the field's schema does not accept is not written. The {@code id} of
 * the body of {@code GET /orders/{orderId}} takes the value of {@code orderId},
 * and {@code orderId} the value a criterion asks of that {@code id}. Built for
 * one example; an object or an array is composed from its members.
 */
final class PropagatedValues implements ValueSource {
   private static final String ORIGIN = "arazzo ";
   private static final String IDENTIFIER = "id";
   private static final Pattern LAST_PARAMETER = Pattern.compile("/\\{([A-Za-z0-9]+(?:Id|ID|_id|-id|_ID|-ID))}$");

   private final SequencedMap<String, PropagatedSource> sources;

   PropagatedValues(SequencedMap<String, PropagatedSource> sources) {
      this.sources = Collections.unmodifiableSequencedMap(new LinkedHashMap<>(sources));
   }

   @Override
   public ValueRank rank() {
      return ValueRank.TECHNIQUE;
   }

   @Override
   public Optional<ResolvedValue> valueOf(ValueField field) {
      SchemaType type = field.schema().type();
      if (type.isObject() || type.isArray()) {
         return Optional.empty();
      }
      String normalized = ValueField.normalized(field.name());
      return sources.entrySet().stream().filter(source -> ValueField.normalized(source.getKey()).equals(normalized))
            .findFirst().or(() -> identifier(field)).map(Map.Entry::getValue)
            .filter(source -> ScenarioCell.accepted(field.schema(), source.value()))
            .map(source -> new ResolvedValue(ScenarioCell.json(field.schema(), source.value()),
                  new ValueOrigin(ValueRank.TECHNIQUE, ORIGIN + source.expression())));
   }

   /**
    * For the {@code id} of the response body of an operation whose path ends with
    * its identifier ({@code GET /orders/{orderId}}), the value that identifier
    * takes; for that identifier, the value a criterion asks of the {@code id}: the
    * resource answered is the one the request names.
    */
   private Optional<Map.Entry<String, PropagatedSource>> identifier(ValueField field) {
      return identifierOf(field.operation()).flatMap(parameter -> named(field, parameter));
   }

   private Optional<Map.Entry<String, PropagatedSource>> named(ValueField field, String parameter) {
      if (field.path().equals(ValuePath.responseBody().property(IDENTIFIER))) {
         return source(parameter);
      }
      return Optional.of(field).filter(asked -> asked.path().equals(ValuePath.parameter(parameter)))
            .flatMap(asked -> source(IDENTIFIER));
   }

   private Optional<Map.Entry<String, PropagatedSource>> source(String name) {
      return sources.entrySet().stream().filter(source -> source.getKey().equals(name)).findFirst();
   }

   /**
    * The identifier the operation's path ends with: a parameter named as an
    * identifier ({@code orderId}, {@code order_id}, {@code order-id}), not
    * {@code {paid}} nor {@code {grid}}.
    */
   static Optional<String> identifierOf(OperationKey operation) {
      Matcher last = LAST_PARAMETER.matcher(operation.value());
      return Optional.of(last).filter(Matcher::find).map(found -> found.group(1));
   }
}
