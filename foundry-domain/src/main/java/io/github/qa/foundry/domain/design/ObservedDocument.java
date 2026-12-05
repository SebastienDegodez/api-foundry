package io.github.qa.foundry.domain.design;

import java.util.Optional;

/**
 * An observed JSON body read member by member for the fields a contract
 * declares (E2.16): its root read once, the object of a member only when a
 * field below it is read. Traffic is untrusted: a body Foundry cannot read as a
 * JSON object carries no field, and a read never fails.
 */
final class ObservedDocument {
   static final ObservedDocument EMPTY = new ObservedDocument(JsonMembers.of(""));

   private final JsonMembers members;

   private ObservedDocument(JsonMembers members) {
      this.members = members;
   }

   static ObservedDocument of(String json) {
      try {
         return new ObservedDocument(JsonMembers.of(json));
      } catch (IndexOutOfBoundsException malformed) {
         return EMPTY;
      }
   }

   /** Whether the call carried this body, readable or not. */
   boolean carried() {
      return this != EMPTY;
   }

   /** The value at that path of the body, if it carries one. */
   Optional<ExampleValue> at(FieldPath path) {
      Optional<String> member = members.member(path.head());
      if (path.tail().isRoot()) {
         return member.map(ExampleValue::new);
      }
      return member.map(ObservedDocument::of).flatMap(child -> child.at(path.tail()));
   }
}
