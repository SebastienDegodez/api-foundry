package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * What the objects and arrays observed at one place held: the tallies of their
 * properties, in the order they first appeared, and of their elements, all one
 * place, {@code items}. A new place is added only while the budget lasts.
 */
final class NestedTallies {
   private static final String PROPERTIES = "properties";
   private static final String REQUIRED = "required";
   private static final String ITEMS = "items";

   private final SequencedMap<String, SchemaTally> properties = new LinkedHashMap<>();
   private final List<SchemaTally> items = new ArrayList<>();

   void addMembers(BodyMembers members, InferenceBudget budget) {
      members.forEach((name, value) -> property(name, budget).ifPresent(tally -> tally.add(value, budget)));
   }

   void addElements(List<BodyValue> elements, InferenceBudget budget) {
      elements.forEach(element -> items(budget).ifPresent(tally -> tally.add(element, budget)));
   }

   private Optional<SchemaTally> property(String name, InferenceBudget budget) {
      if (!properties.containsKey(name) && budget.place()) {
         properties.put(name, new SchemaTally());
      }
      return Optional.ofNullable(properties.get(name));
   }

   private Optional<SchemaTally> items(InferenceBudget budget) {
      if (items.isEmpty() && budget.place()) {
         items.add(new SchemaTally());
      }
      return items.stream().findFirst();
   }

   /**
    * Its schema entries: the properties and the required ones, those present in
    * every one of the objects observed; the items.
    */
   SequencedMap<String, DocumentNode> schema(int objects) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      SequencedMap<String, DocumentNode> schemas = new LinkedHashMap<>();
      properties.forEach((name, tally) -> schemas.put(name, tally.schema()));
      List<DocumentNode> required = properties.entrySet().stream()
            .filter(property -> property.getValue().present() == objects)
            .map(property -> (DocumentNode) Documents.text(property.getKey())).toList();
      Optional.of(schemas).filter(map -> !map.isEmpty())
            .ifPresent(map -> entries.put(PROPERTIES, new DocumentMapping(map)));
      Optional.of(required).filter(list -> !list.isEmpty())
            .ifPresent(list -> entries.put(REQUIRED, new DocumentSequence(list)));
      items.forEach(tally -> entries.put(ITEMS, tally.schema()));
      return entries;
   }

   void fields(SchemaPath at, int objects, List<InferredField> into) {
      properties.forEach((name, tally) -> tally.listed(at.property(name), objects, into));
      items.forEach(tally -> tally.unlisted(at.items(), into));
   }
}
