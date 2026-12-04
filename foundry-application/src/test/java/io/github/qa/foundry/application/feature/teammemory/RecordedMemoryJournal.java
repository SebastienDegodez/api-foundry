package io.github.qa.foundry.application.feature.teammemory;

import io.github.qa.foundry.application.teamcontext.port.MemoryJournal;
import io.github.qa.foundry.domain.shared.TeamSpaceId;
import io.github.qa.foundry.domain.teamcontext.MemoryEntry;
import io.github.qa.foundry.domain.teamcontext.TeamMemory;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;

/**
 * In-memory memory journal of the acceptance tests, one list of entries per
 * team space. The journal kept on disk is proven by the foundry-infrastructure
 * and foundry-app tests.
 */
public final class RecordedMemoryJournal implements MemoryJournal {
   private final Map<TeamSpaceId, List<MemoryEntry>> entries = new HashMap<>();
   private final List<String> authors = new ArrayList<>();

   @Override
   public void record(TeamSpaceId teamSpaceId, MemoryEntry entry, String author) {
      entries.computeIfAbsent(teamSpaceId, space -> new ArrayList<>()).add(entry);
      authors.add(author);
   }

   /** The author of each entry, in the order they were recorded. */
   public List<String> authors() {
      return List.copyOf(authors);
   }

   @Override
   public TeamMemory memory(TeamSpaceId teamSpaceId) {
      return new TeamMemory(entries.getOrDefault(teamSpaceId, List.of()));
   }
}
