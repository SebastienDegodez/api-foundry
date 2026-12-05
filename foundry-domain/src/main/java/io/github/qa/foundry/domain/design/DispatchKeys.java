package io.github.qa.foundry.domain.design;

import java.math.BigDecimal;
import java.math.RoundingMode;
import java.util.HashMap;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Stream;

/**
 * The path parameter values each operation's examples already took in one
 * design, so that each example of an operation takes its own: Microcks
 * dispatches {@code /pastry/{name}} on them and serves one example per value
 * (PRD §5, E1.2). Each path parameter is told apart by its
 * {@link FieldAddress}, its operation and its path. Lives for one design; the
 * next design starts empty.
 */
final class DispatchKeys {
   private static final ValueOrigin ORIGIN = ValueOrigin.dispatchKey();
   private static final int NUMBERED_CANDIDATES = 1000;

   private final Map<FieldAddress, TakenValues> taken = new HashMap<>();

   /**
    * The first candidate the field's operation has not taken yet, now taken: the
    * resolved value, then the other values of the sources, then the next value the
    * contract enumerates (origin {@code contract}), else a number counted from the
    * field's minimum (else 1), or a text numbered after the resolved value
    * ({@code Millefeuille-2}) or after the parameter itself ({@code name-1}),
    * origin {@code dispatch key}. Only a candidate the schema accepts is taken
    * besides the resolved one; with none left, the parameter keeps its resolved
    * value.
    */
   Optional<ResolvedValue> claim(ValueField field, Optional<ResolvedValue> resolved,
         Stream<ResolvedValue> alternatives) {
      TakenValues used = of(field);
      Stream<ResolvedValue> accepted = Stream.concat(alternatives, numbered(field, resolved))
            .filter(candidate -> field.schema().accepts(candidate.value()));
      return Stream.concat(resolved.stream(), accepted).filter(candidate -> used.take(candidate.value())).findFirst()
            .or(() -> resolved);
   }

   /**
    * The same values taken, apart from these from now on: a trial design takes its
    * values there, and they are adopted only when its example is kept.
    */
   DispatchKeys copy() {
      DispatchKeys copied = new DispatchKeys();
      taken.forEach((address, values) -> copied.taken.put(address, values.copy()));
      return copied;
   }

   /** Takes every value a trial took, as the trial took them. */
   void adopt(DispatchKeys trial) {
      taken.clear();
      trial.taken.forEach((address, values) -> taken.put(address, values.copy()));
   }

   /** The value a technique set on the path parameter, taken. */
   void take(ValueField field, ExampleValue value) {
      of(field).take(value);
   }

   private TakenValues of(ValueField field) {
      return taken.computeIfAbsent(field.address(), address -> new TakenValues());
   }

   private static Stream<ResolvedValue> numbered(ValueField field, Optional<ResolvedValue> resolved) {
      SchemaSpec schema = field.schema();
      if (schema.enumeration().enumerates()) {
         return schema.enumeration().first(NUMBERED_CANDIDATES).stream()
               .map(value -> new ResolvedValue(value, ValueOrigin.contract()));
      }
      if (schema.isNumeric()) {
         BigDecimal first = schema.range().minimum().map(NumericBound::value)
               .map(least -> least.setScale(0, RoundingMode.CEILING)).orElse(BigDecimal.ONE);
         return Stream.iterate(first, number -> number.add(BigDecimal.ONE)).limit(NUMBERED_CANDIDATES)
               .map(number -> dispatched(new ExampleValue(number.toPlainString())));
      }
      if (!schema.isText()) {
         return Stream.empty();
      }
      String base = resolved.map(value -> value.value().text()).orElseGet(field::name);
      int first = resolved.isPresent() ? 2 : 1;
      return Stream.iterate(first, number -> number + 1).limit(NUMBERED_CANDIDATES)
            .map(number -> dispatched(ExampleValue.ofText(base + "-" + number)));
   }

   private static ResolvedValue dispatched(ExampleValue value) {
      return new ResolvedValue(value, ORIGIN);
   }
}
