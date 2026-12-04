package io.github.qa.foundry.domain.design;

import java.util.List;
import java.util.Optional;

/**
 * The comparison of one operation's calls with its contract (E2.9): the calls
 * each scope was judged on, and the divergences found.
 */
public final class OperationTally {
   private final JudgedCalls judged = new JudgedCalls();
   private final FoundDivergences found = new FoundDivergences();

   /** One more call of the operation. */
   void observe() {
      judged.judge(DivergencePlace.calls());
   }

   /**
    * What one call showed; a call one of whose bodies was not read is counted
    * unread.
    */
   void keep(CallFindings findings, Optional<String> trace) {
      findings.scopes().judged().forEach(judged::judge);
      judged.unread().unnamed(findings.scopes().unnamed());
      findings.findings().forEach(finding -> found.add(finding, trace));
      if (findings.scopes().partlyUnread()) {
         unread();
      }
   }

   /** One call not read. */
   void unread() {
      judged.unread().unreadCall();
   }

   boolean diverges() {
      return found.any();
   }

   /** The calls of the operation. */
   public int calls() {
      return judged.of(DivergencePlace.calls());
   }

   /** Breaking when one of its divergences is. */
   public DivergenceImpact impact() {
      return found.impact().orElse(DivergenceImpact.NON_BREAKING);
   }

   /** The divergences listed, the first to appear first. */
   public List<ListedDivergence> divergences() {
      return found.listed();
   }

   /** The calls the field of that divergence could be judged on. */
   public int of(ListedDivergence divergence) {
      return judged.of(divergence.key().place().scope());
   }

   /** The divergences beyond those listed. */
   public int unlisted() {
      return found.unlisted();
   }

   /** The calls not read. */
   public int unreadCalls() {
      return judged.unread().calls();
   }

   /** The names never listed. */
   public int unnamedFields() {
      return judged.unread().names();
   }
}
