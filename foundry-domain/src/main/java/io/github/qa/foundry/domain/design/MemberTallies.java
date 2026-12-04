package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * The members of the objects observed at one place (§11 Données): the tally of
 * each property by name, in the order they first appeared, and one tally of
 * every member whose name reads as a value ({@link ValueLikeName}), its name
 * never kept. A place whose names are many and rarely seen again, at least
 * {@value #MAP_NAMES} with half of them in at most a quarter of its objects, is
 * a map keyed by values: its members are merged into one schema,
 * {@code additionalProperties}, and none of its names is written.
 */
final class MemberTallies {
   static final int MAP_NAMES = 20;
   private static final String PROPERTIES = "properties";
   private static final String REQUIRED = "required";
   private static final String ADDITIONAL = "additionalProperties";
   private static final String ANY = "*";

   private final SequencedMap<String, SchemaTally> properties = new LinkedHashMap<>();
   private final List<SchemaTally> valued = new ArrayList<>();

   void add(String name, BodyValue value, InferenceBudget budget) {
      if (ValueLikeName.reads(name)) {
         valued().add(value, budget);
         return;
      }
      property(name, budget).ifPresent(tally -> tally.add(value, budget));
   }

   private Optional<SchemaTally> property(String name, InferenceBudget budget) {
      if (!properties.containsKey(name) && budget.place()) {
         properties.put(name, new SchemaTally());
      }
      return Optional.ofNullable(properties.get(name));
   }

   /**
    * Its schema entries: the properties and the required ones, those present in
    * every one of the objects observed, then the members named by values; a map
    * only the latter, all its members merged.
    */
   SequencedMap<String, DocumentNode> schema(int objects) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      if (map(objects)) {
         entries.put(ADDITIONAL, merged().schema());
         return entries;
      }
      SequencedMap<String, DocumentNode> schemas = new LinkedHashMap<>();
      properties.forEach((name, tally) -> schemas.put(name, tally.schema()));
      List<DocumentNode> required = properties.entrySet().stream()
            .filter(property -> property.getValue().present() == objects)
            .map(property -> (DocumentNode) Documents.text(property.getKey())).toList();
      Optional.of(schemas).filter(map -> !map.isEmpty())
            .ifPresent(map -> entries.put(PROPERTIES, new DocumentMapping(map)));
      Optional.of(required).filter(list -> !list.isEmpty())
            .ifPresent(list -> entries.put(REQUIRED, new DocumentSequence(list)));
      valued.forEach(tally -> entries.put(ADDITIONAL, tally.schema()));
      return entries;
   }

   /** Its fields: each property, then the members named by values as {@code *}. */
   void fields(SchemaPath at, int objects, List<InferredField> into) {
      if (map(objects)) {
         merged().listed(at.property(ANY), objects, into);
         return;
      }
      properties.forEach((name, tally) -> tally.listed(at.property(name), objects, into));
      valued.forEach(tally -> tally.listed(at.property(ANY), objects, into));
   }

   /** How many member names it did not write, those under it included. */
   int hiddenNames(int objects) {
      int nested = properties.values().stream().mapToInt(SchemaTally::hiddenNames).sum()
            + valued.stream().mapToInt(SchemaTally::hiddenNames).sum();
      int named = map(objects) ? properties.values().stream().mapToInt(SchemaTally::present).sum() : 0;
      return named + valued.stream().mapToInt(SchemaTally::present).sum() + nested;
   }

   private boolean map(int objects) {
      long rare = properties.values().stream().filter(tally -> tally.present() * 4 <= objects).count();
      return properties.size() >= MAP_NAMES && rare * 2 >= properties.size();
   }

   /** The one tally of the members named by values, made when the first comes. */
   private SchemaTally valued() {
      if (valued.isEmpty()) {
         valued.add(new SchemaTally());
      }
      return valued.getFirst();
   }

   private SchemaTally merged() {
      SchemaTally merged = new SchemaTally();
      valued.forEach(tally -> tally.mergeInto(merged));
      properties.values().forEach(tally -> tally.mergeInto(merged));
      return merged;
   }

   void mergeInto(MemberTallies target) {
      properties.forEach(
            (name, tally) -> tally.mergeInto(target.properties.computeIfAbsent(name, any -> new SchemaTally())));
      valued.forEach(tally -> tally.mergeInto(target.valued()));
   }
}
