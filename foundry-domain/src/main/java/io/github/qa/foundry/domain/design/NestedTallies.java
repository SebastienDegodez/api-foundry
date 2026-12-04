package io.github.qa.foundry.domain.design;

import java.util.ArrayList;
import java.util.LinkedHashMap;
import java.util.List;
import java.util.Optional;
import java.util.SequencedMap;

/**
 * What the objects and arrays observed at one place held: their members
 * ({@link MemberTallies}) and their elements, all one place, {@code items}. A
 * new place is added only while the budget lasts.
 */
final class NestedTallies {
   private static final String ITEMS = "items";

   private final MemberTallies members = new MemberTallies();
   private final List<SchemaTally> items = new ArrayList<>();

   void addMembers(BodyMembers observed, InferenceBudget budget) {
      observed.forEach((name, value) -> members.add(name, value, budget));
   }

   void addElements(List<BodyValue> elements, InferenceBudget budget) {
      elements.forEach(element -> items(budget).ifPresent(tally -> tally.add(element, budget)));
   }

   private Optional<SchemaTally> items(InferenceBudget budget) {
      if (items.isEmpty() && budget.place()) {
         items.add(new SchemaTally());
      }
      return items.stream().findFirst();
   }

   /** Its schema entries: those of its members, then the items. */
   SequencedMap<String, DocumentNode> schema(int objects) {
      SequencedMap<String, DocumentNode> entries = new LinkedHashMap<>(members.schema(objects));
      items.forEach(tally -> entries.put(ITEMS, tally.schema()));
      return entries;
   }

   void fields(SchemaPath at, int objects, List<InferredField> into) {
      members.fields(at, objects, into);
      items.forEach(tally -> tally.unlisted(at.items(), into));
   }

   int hiddenNames(int objects) {
      return members.hiddenNames(objects) + items.stream().mapToInt(SchemaTally::hiddenNames).sum();
   }

   void mergeInto(NestedTallies target) {
      members.mergeInto(target.members);
      items.forEach(tally -> {
         if (target.items.isEmpty()) {
            target.items.add(new SchemaTally());
         }
         tally.mergeInto(target.items.getFirst());
      });
   }
}
