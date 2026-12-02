package io.github.qa.foundry.domain.design;

import io.github.qa.foundry.domain.shared.OperationKey;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.Optional;
import java.util.stream.Collectors;
import java.util.stream.IntStream;

/**
 * The values of one example as the designer resolves them: each field asks the
 * {@link ValueResolution}, an object without a value of its own is made of its
 * properties' values, an array of its items' values. Keeps the origin of every
 * resolved value and the notes on them (E1.8). In required-only mode (E1.16) an
 * object is always made of its required properties only.
 */
final class ExampleValues {
   private static final String BODY = "body";

   private final OperationKey operation;
   private final ValueResolution resolution;
   private final List<ValueTrace> traces = new ArrayList<>();
   private final List<ValueNote> notes = new ArrayList<>();

   ExampleValues(OperationKey operation, ValueResolution resolution) {
      this.operation = operation;
      this.resolution = resolution;
   }

   Optional<ExampleValue> parameter(String name, SchemaSpec schema) {
      return resolve(new ValueField(operation, ValuePath.parameter(name), name, schema, Optional.empty()));
   }

   Optional<ExampleValue> requestBody(SchemaSpec schema) {
      return resolve(new ValueField(operation, ValuePath.requestBody(), BODY, schema, Optional.empty()));
   }

   /**
    * The response body: its schema's value, the first declared example enclosing
    * it; the declared example alone without schema.
    */
   Optional<ExampleValue> responseBody(Optional<SchemaSpec> schema, Optional<ExampleValue> declared) {
      if (schema.isEmpty()) {
         declared
               .ifPresent(value -> traces.add(new ValueTrace(ValuePath.responseBody(), value, ValueOrigin.contract())));
         return declared;
      }
      return resolve(new ValueField(operation, ValuePath.responseBody(), BODY, schema.get(), declared));
   }

   ValueTraces traces() {
      return new ValueTraces(traces, notes);
   }

   private Optional<ExampleValue> resolve(ValueField field) {
      SchemaStructure structure = field.schema().structure();
      if (!(resolution.requiredOnly() && structure.isComposite())) {
         Optional<ResolvedValue> resolved = resolution.resolve(field);
         if (resolved.isPresent()) {
            traces.add(new ValueTrace(field.path(), resolved.get().value(), resolved.get().origin()));
            return resolved.map(ResolvedValue::value);
         }
      }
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
      if (resolution.requiredOnly() && names.isEmpty()) {
         notes.add(new ValueNote(field.path(), ValueNote.NO_REQUIRED_FIELD));
      }
      Map<String, ExampleValue> declared = field.enclosing().flatMap(JsonText::members)
            .<Map<String, ExampleValue>>map(members -> members).orElse(Map.of());
      String members = names.stream()
            .flatMap(name -> properties.schema(name)
                  .flatMap(schema -> resolve(new ValueField(operation, field.path().property(name), name, schema,
                        Optional.ofNullable(declared.get(name)))))
                  .map(value -> JsonText.quoted(name) + ":" + value.json()).stream())
            .collect(Collectors.joining(","));
      return new ExampleValue("{" + members + "}");
   }

   /**
    * An array of its items' values: one per element of the enclosing declared
    * example, else one; an empty array without item schema or item value.
    */
   private ExampleValue array(ValueField field, Optional<SchemaSpec> items) {
      List<Optional<ExampleValue>> declared = field.enclosing().flatMap(JsonText::elements)
            .map(elements -> elements.stream().map(Optional::of).toList()).orElse(List.of(Optional.empty()));
      String elements = items.map(schema -> IntStream.range(0, declared.size())
            .mapToObj(index -> resolve(
                  new ValueField(operation, field.path().element(index), field.name(), schema, declared.get(index))))
            .flatMap(Optional::stream).map(ExampleValue::json).collect(Collectors.joining(","))).orElse("");
      return new ExampleValue("[" + elements + "]");
   }
}
