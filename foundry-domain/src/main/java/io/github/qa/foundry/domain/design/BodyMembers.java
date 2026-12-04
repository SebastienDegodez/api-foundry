package io.github.qa.foundry.domain.design;

import java.util.Collections;
import java.util.SequencedMap;
import java.util.function.BiConsumer;

/**
 * The members of an observed JSON object, by name, in the order they came; a
 * name repeated keeps its first value. It holds the map {@link BodyReader}
 * built, read only, never copied.
 */
final class BodyMembers {
   private final SequencedMap<String, BodyValue> members;

   BodyMembers(SequencedMap<String, BodyValue> members) {
      this.members = Collections.unmodifiableSequencedMap(members);
   }

   void forEach(BiConsumer<String, BodyValue> action) {
      members.forEach(action);
   }
}
