package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * Resolves a field with the {@link ValueResolution}; a response field first
 * reuses the value its request gave the field of the same name, when its own
 * schema accepts that value (E1.8). An object without a value of its own is
 * made of its properties' values, an array of its items' values. In
 * required-only mode (E1.16) an object is always made of its required
 * properties only, and one that requires none is noted {@code NoRequiredField}.
 */
final class ValueComposer {
   private final ValueResolution resolution;
   private final ValueRecorder recorder;

   ValueComposer(ValueResolution resolution, ValueRecorder recorder) {
      this.resolution = resolution;
      this.recorder = recorder;
   }

   Optional<ExampleValue> resolve(ValueField field) {
      SchemaStructure structure = field.schema().structure();
      boolean composedOnly = resolution.requiredOnly() && structure.isComposite();
      Optional<ResolvedValue> resolved = composedOnly
            ? Optional.empty()
            : recorder.recorded(field.path().requestCounterparts())
                  .filter(requested -> field.schema().accepts(requested.value())).or(() -> resolution.resolve(field));
      return resolved.map(value -> recorder.record(field.path(), value)).or(() -> composed(field, structure));
   }

   /** The value a technique sets at {@code path}, traced to that technique. */
   ExampleValue designed(ValuePath path, ResolvedValue designed) {
      return recorder.replace(path, designed);
   }

   /**
    * The value a technique sets on a parameter, traced to that technique and, for
    * a path parameter, taken from the other examples of its operation (PRD §5).
    */
   ExampleValue designed(ValueField parameter, ResolvedValue designed) {
      resolution.take(parameter, designed.value());
      return recorder.replace(parameter.path(), designed);
   }

   /** A value the contract declares where no schema describes it. */
   Optional<ExampleValue> declared(ValuePath path, Optional<ExampleValue> declared) {
      return declared.map(value -> recorder.record(path, new ResolvedValue(value, ValueOrigin.contract())));
   }

   ValueTraces traces() {
      return recorder.traces();
   }

   private Optional<ExampleValue> composed(ValueField field, SchemaStructure structure) {
      if (structure.type().isObject()) {
         return Optional.of(object(field, structure.members().properties()));
      }
      if (structure.type().isArray()) {
         return Optional.of(array(field, structure.members().items()));
      }
      return Optional.empty();
   }

   private ExampleValue object(ValueField field, Properties properties) {
      List<String> names = resolution.requiredOnly() ? properties.required() : properties.names();
      if (names.isEmpty() && resolution.requiredOnly()) {
         recorder.note(field.path(), ValueNote.NO_REQUIRED_FIELD);
      }
      Map<String, ExampleValue> declared = contractExample(field).flatMap(JsonText::members)
            .<Map<String, ExampleValue>>map(members -> members).orElse(Map.of());
      String members = names.stream()
            .flatMap(name -> properties.schema(name)
                  .flatMap(schema -> resolve(field.property(name, schema, Optional.ofNullable(declared.get(name)))))
                  .map(value -> JsonText.quoted(name) + ":" + value.json()).stream())
            .collect(Collectors.joining(","));
      return new ExampleValue("{" + members + "}");
   }

   /**
    * An array of its items' values: one per element of the declared example, else
    * one; an empty array without item schema or item value.
    */
   private ExampleValue array(ValueField field, Optional<SchemaSpec> items) {
      List<Optional<ExampleValue>> declared = contractExample(field).flatMap(JsonText::elements)
            .map(elements -> elements.stream().map(Optional::of).toList()).orElse(List.of(Optional.empty()));
      String elements = items.map(schema -> IntStream.range(0, declared.size())
            .mapToObj(index -> resolve(field.element(index, schema, declared.get(index)))).flatMap(Optional::stream)
            .map(ExampleValue::json).collect(Collectors.joining(","))).orElse("");
      return new ExampleValue("[" + elements + "]");
   }

   /**
    * The value the contract declares for a composite field, whose members or
    * elements it gives: the enclosing declared example, else the schema's own.
    */
   private static Optional<ExampleValue> contractExample(ValueField field) {
      return field.enclosing().or(() -> field.schema().declared().first());
   }
}
