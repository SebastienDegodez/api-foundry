package io.github.qa.foundry.domain.traffic;

import io.github.qa.foundry.domain.shared.TeamSpaceId;
import java.util.HashMap;
import java.util.Map;

/**
 * The spans a queue holds, per team space (E2.1, §11 Scalabilité): a
 * first-class collection that never changes, each change giving another.
 */
public final class QueuedSpans {
   private final Map<TeamSpaceId, SpanCount> held;

   private QueuedSpans(Map<TeamSpaceId, SpanCount> held) {
      this.held = Map.copyOf(held);
   }

   public static QueuedSpans none() {
      return new QueuedSpans(Map.of());
   }

   /** The spans queued for all team spaces. */
   public SpanCount all() {
      return held.values().stream().reduce(SpanCount.none(), SpanCount::plus);
   }

   /** The spans queued for this team space. */
   public SpanCount of(TeamSpaceId teamSpaceId) {
      return held.getOrDefault(teamSpaceId, SpanCount.none());
   }

   /** These, and the spans of an export of this team space queued. */
   public QueuedSpans with(TeamSpaceId teamSpaceId, SpanCount spans) {
      return changed(teamSpaceId, of(teamSpaceId).plus(spans));
   }

   /** These, without the spans of an export of this team space taken out. */
   public QueuedSpans without(TeamSpaceId teamSpaceId, SpanCount spans) {
      return changed(teamSpaceId, of(teamSpaceId).minus(spans));
   }

   private QueuedSpans changed(TeamSpaceId teamSpaceId, SpanCount spans) {
      Map<TeamSpaceId, SpanCount> changed = new HashMap<>(held);
      changed.put(teamSpaceId, spans);
      changed.values().removeIf(SpanCount::isNone);
      return new QueuedSpans(changed);
   }
}
