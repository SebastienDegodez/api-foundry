package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * A JSON object an observed call carries, read once, member by member, for the
 * comparison with its contract (E2.9). Traffic is untrusted (§11 Données): a
 * body over {@value #LARGEST} characters, or an object that does not close, is
 * not read ({@link UnreadableBody}); at most {@value #MOST_MEMBERS} of its
 * members are looked at by name, the others counted.
 */
final class ObservedObject {
   static final int LARGEST = 1_048_576;
   static final int MOST_MEMBERS = 256;
   private static final String OPENING = "{";

   private final JsonMembers members;

   private ObservedObject(JsonMembers members) {
      this.members = members;
   }

   /**
    * The object a JSON value is; none for another JSON value.
    *
    * @throws UnreadableBody
    *            for a value too large, or an object that does not close
    */
   static Optional<ObservedObject> read(ExampleValue value) {
      if (value.json().length() > LARGEST) {
         throw new UnreadableBody();
      }
      if (!value.json().startsWith(OPENING)) {
         return Optional.empty();
      }
      try {
         return Optional.of(new ObservedObject(JsonMembers.object(value.json())));
      } catch (IllegalArgumentException | IndexOutOfBoundsException malformed) {
         throw new UnreadableBody();
      }
   }

   /** The value of the member of that name, if it carries one. */
   Optional<ExampleValue> member(String name) {
      return members.member(name).map(ExampleValue::new);
   }

   /**
    * The names of its first {@value #MOST_MEMBERS} members, in order, unquoted.
    */
   List<String> names() {
      return members.names().stream().limit(MOST_MEMBERS).map(name -> name.substring(1, name.length() - 1)).toList();
   }

   /** How many members it carries beyond {@value #MOST_MEMBERS}. */
   int beyond() {
      return Math.max(0, members.names().size() - MOST_MEMBERS);
   }
}
