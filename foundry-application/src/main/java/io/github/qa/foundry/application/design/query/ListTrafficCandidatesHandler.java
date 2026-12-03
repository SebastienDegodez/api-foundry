package io.github.qa.foundry.application.design.query;

/** Handles {@link ListTrafficCandidates} through {@link TrafficCandidates}. */
public final class ListTrafficCandidatesHandler {
   private final TrafficCandidates candidates;

   public ListTrafficCandidatesHandler(TrafficCandidates candidates) {
      this.candidates = candidates;
   }

   public TrafficCandidateList handle(ListTrafficCandidates query) {
      return candidates.of(query.teamSpaceId());
   }
}
