package io.github.qa.foundry.application.teamcontext.port;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.MemoryEntry;
import io.github.qa.foundry.domain.teamcontext.TeamMemory;
import java.util.List;

/**
 * The memory journal of each team space (E4.2, PRD H1): « Remember this
 * confirmation or this discard of a learned value, by whom; what does this team
 * space remember? » Kept by Foundry, never in the team's repository; a team
 * space reads only its own (§11 Isolation).
 */
public interface MemoryJournal {
   void record(TeamSpaceId teamSpaceId, MemoryEntry entry, String author);

   TeamMemory memory(TeamSpaceId teamSpaceId);

   /** The journal of an instance that keeps no memory: it remembers nothing. */
   static MemoryJournal none() {
      return new MemoryJournal() {
         @Override
         public void record(TeamSpaceId teamSpaceId, MemoryEntry entry, String author) {
            // nothing is remembered
         }

         @Override
         public TeamMemory memory(TeamSpaceId teamSpaceId) {
            return new TeamMemory(List.of());
         }
      };
   }
}
