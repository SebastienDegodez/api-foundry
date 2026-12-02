package io.github.qa.foundry.domain.design;

import java.util.HashMap;
import java.util.HashSet;
import java.util.Map;
import java.util.Optional;
import java.util.Set;
import java.util.stream.Stream;

/**
 * The path parameter values each operation's examples already took in one
 * design, so that each example of an operation takes its own: Microcks
 * dispatches {@code /pastry/{name}} on them and serves one example per value
 * (PRD §5, E1.2). Lives for one design; the next design starts empty.
 */
final class DispatchKeys {
   private static final ValueOrigin ORIGIN = new ValueOrigin(ValueRank.GENERATORS, "dispatch key");

   private final Map<String, Set<ExampleValue>> taken = new HashMap<>();

   /**
    * The first candidate the field's operation has not taken yet, now taken; the
    * resolved value then, else, a number counted from 1, or a text numbered after
    * the resolved value ({@code Millefeuille-2}) or after the parameter itself
    * ({@code name-1}), origin {@code dispatch key}. A parameter of another type
    * keeps its resolved value.
    */
   Optional<ResolvedValue> claim(ValueField field, Optional<ResolvedValue> resolved,
         Stream<ResolvedValue> alternatives) {
      Set<ExampleValue> used = taken.computeIfAbsent(field.operation().value() + " " + field.path().text(),
            key -> new HashSet<>());
      Optional<ResolvedValue> claimed = Stream.of(resolved.stream(), alternatives, numbered(field, resolved))
            .flatMap(candidates -> candidates).filter(candidate -> used.add(candidate.value())).findFirst();
      return claimed.or(() -> resolved);
   }

   private static Stream<ResolvedValue> numbered(ValueField field, Optional<ResolvedValue> resolved) {
      SchemaSpec schema = field.schema();
      if (schema.isNumeric()) {
         return Stream.iterate(1, number -> number + 1).map(number -> dispatched(new ExampleValue(number.toString())));
      }
      if (!schema.isText()) {
         return Stream.empty();
      }
      String base = resolved.map(value -> value.value().text()).orElseGet(field::name);
      int first = resolved.isPresent() ? 2 : 1;
      return Stream.iterate(first, number -> number + 1)
            .map(number -> dispatched(ExampleValue.ofText(base + "-" + number)));
   }

   private static ResolvedValue dispatched(ExampleValue value) {
      return new ResolvedValue(value, ORIGIN);
   }
}
