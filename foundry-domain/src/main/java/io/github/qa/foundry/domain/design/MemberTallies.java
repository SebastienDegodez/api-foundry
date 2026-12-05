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
 * never kept. A place of at least {@value #MAP_NAMES} names, most of them seen
 * in a single object or reading as values, is a map keyed by values: its
 * members are merged into one schema, {@code additionalProperties}, and none of
 * their names is written, but for the names present in at least half of its
 * objects, which stay properties. A place of variants (a union, a partial
 * update) names the same members again from object to object: its names are all
 * written.
 */
final class MemberTallies {
   static final int MAP_NAMES = 20;
   /**
    * The fewest objects in which names seen once tell a map: in fewer, a large
    * object seen once or twice keeps its names as properties.
    */
   static final int MAP_OBJECTS = 3;
   private static final String PROPERTIES = "properties";
   private static final String REQUIRED = "required";
   private static final String ADDITIONAL = "additionalProperties";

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
    * every one of the objects observed, then the members named by values, all
    * merged into one schema; in a map, the members not kept as properties too.
    */
   SequencedMap<String, DocumentNode> schema(int objects) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>();
      SequencedMap<String, SchemaTally> named = named(objects);
      SequencedMap<String, DocumentNode> schemas = new LinkedHashMap<>();
      named.forEach((name, tally) -> schemas.put(name, tally.schema()));
      List<DocumentNode> required = named.entrySet().stream()
            .filter(property -> property.getValue().present() == objects)
            .map(property -> (DocumentNode) Documents.text(property.getKey())).toList();
      Optional.of(schemas).filter(map -> !map.isEmpty())
            .ifPresent(map -> entries.put(PROPERTIES, new DocumentMapping(map)));
      Optional.of(required).filter(list -> !list.isEmpty())
            .ifPresent(list -> entries.put(REQUIRED, new DocumentSequence(list)));
      unnamed(objects).ifPresent(tally -> entries.put(ADDITIONAL, tally.schema()));
      return entries;
   }

   /**
    * Its fields: each property, then the members not named as {@code *}, each of
    * them one entry of the map.
    */
   void fields(SchemaPath at, int objects, List<InferredField> into) {
      named(objects).forEach((name, tally) -> tally.listed(at.property(name), objects, into));
      unnamed(objects).ifPresent(tally -> tally.listed(at.entries(), tally.present(), into));
   }

   /** How many members it did not name, those under it included. */
   int hiddenNames(int objects) {
      int nested = properties.values().stream().mapToInt(SchemaTally::hiddenNames).sum()
            + valued.stream().mapToInt(SchemaTally::hiddenNames).sum();
      return unnamed(objects).map(SchemaTally::present).orElse(0) + nested;
   }

   /**
    * The properties written by name: all of them, or in a map the frequent ones.
    */
   private SequencedMap<String, SchemaTally> named(int objects) {
      SequencedMap<String, SchemaTally> named = new LinkedHashMap<>(properties);
      if (map(objects)) {
         named.values().removeIf(tally -> !frequent(tally, objects));
      }
      return named;
   }

   /**
    * The members not named, merged: those named by values, in a map the rare ones.
    */
   private Optional<SchemaTally> unnamed(int objects) {
      List<SchemaTally> merged = new ArrayList<>(valued);
      if (map(objects)) {
         properties.values().stream().filter(tally -> !frequent(tally, objects)).forEach(merged::add);
      }
      if (merged.isEmpty()) {
         return Optional.empty();
      }
      SchemaTally unnamed = new SchemaTally();
      merged.forEach(tally -> tally.mergeInto(unnamed));
      return Optional.of(unnamed);
   }

   private static boolean frequent(SchemaTally tally, int objects) {
      return tally.present() * 2 >= objects;
   }

   /**
    * At least {@value #MAP_NAMES} names, most of them reading as values, or seen
    * in one object only among at least {@value #MAP_OBJECTS} objects.
    */
   private boolean map(int objects) {
      int values = valued.stream().mapToInt(SchemaTally::present).sum();
      int names = properties.size() + values;
      long once = properties.values().stream().filter(tally -> tally.present() == 1).count();
      return names >= MAP_NAMES && (objects >= MAP_OBJECTS && once * 2 > properties.size() || values * 2 > names);
   }

   /** The one tally of the members named by values, made when the first comes. */
   private SchemaTally valued() {
      if (valued.isEmpty()) {
         valued.add(new SchemaTally());
      }
      return valued.getFirst();
   }

   void mergeInto(MemberTallies target) {
      properties.forEach(
            (name, tally) -> tally.mergeInto(target.properties.computeIfAbsent(name, any -> new SchemaTally())));
      valued.forEach(tally -> tally.mergeInto(target.valued()));
   }
}
