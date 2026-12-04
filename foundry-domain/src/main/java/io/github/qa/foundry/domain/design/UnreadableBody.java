package io.github.qa.foundry.domain.design;

/**
 * A body Foundry does not read (E2.9, §11 Données): over
 * {@value ObservedObject#LARGEST} characters, or an object that does not close
 * where it should. Its call is counted unread, never failing the list.
 */
final class UnreadableBody extends RuntimeException {
   private static final long serialVersionUID = 1L;

   UnreadableBody() {
      super("unreadable body", null, false, false);
   }
}
