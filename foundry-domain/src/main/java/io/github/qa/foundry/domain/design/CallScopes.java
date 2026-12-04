package io.github.qa.foundry.domain.design;

import java.util.LinkedHashSet;
import java.util.Set;

/**
 * What one call could be judged on (E2.9): the scopes it counts in, its status
 * or an object of a side's body; and what it did not read, a body or names
 * never listed.
 */
final class CallScopes {
   private final Set<String> judged = new LinkedHashSet<>();
   private final UnreadCounts unread = new UnreadCounts();

   void judge(String scope) {
      judged.add(scope);
   }

   void unnamed(int count) {
      unread.unnamed(count);
   }

   void unread() {
      unread.unreadCall();
   }

   /** These scopes and counts added to those of a part of the same call. */
   void keep(CallScopes other) {
      judged.addAll(other.judged);
      unread.unnamed(other.unnamed());
   }

   Set<String> judged() {
      return Set.copyOf(judged);
   }

   int unnamed() {
      return unread.names();
   }

   /** Whether a body of the call was not read. */
   boolean partlyUnread() {
      return unread.calls() > 0;
   }
}
