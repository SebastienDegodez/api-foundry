package io.github.qa.foundry.application.design.query;

import java.util.List;
import java.util.Optional;

/**
 * Read Model of the Sources screen (zone 2, traffic mapping) and of the
 * Contract vs traffic screen (zone 5, unmatched traffic), E2.4: each API the
 * team space owns or shares, with the names that bind flows to it and the flows
 * bound to it; the flows no rule binds, in the order they first appeared, at
 * most {@value #LISTED}, the others counted in {@code unlisted}; the sources
 * that did not answer.
 */
public record TrafficFlowBindings(List<ApiCorrespondenceView> apis, List<UnmatchedFlowView> unmatched, int unlisted,
      List<String> unreached) {
   /** The unmatched flows, and the flows bound to one API, listed at most. */
   public static final int LISTED = 100;

   public TrafficFlowBindings {
      apis = List.copyOf(apis);
      unmatched = List.copyOf(unmatched);
      unreached = List.copyOf(unreached);
   }

   /**
    * One API, the names that bind flows to it, and the flows bound to it, at most
    * {@value #LISTED}, the others counted in {@code unlisted}.
    */
   public record ApiCorrespondenceView(String apiName, String apiVersion, List<CorrespondenceView> correspondences,
         List<BoundFlowView> flows, int unlisted) {
      public ApiCorrespondenceView {
         correspondences = List.copyOf(correspondences);
         flows = List.copyOf(flows);
      }
   }

   /**
    * A name that binds a flow, and its rule: {@code service-name},
    * {@code microcks-label} or {@code team-mapping}.
    */
   public record CorrespondenceView(String rule, String name) {
   }

   /**
    * A flow bound to the API: its service, the rule that bound it, its exchanges.
    */
   public record BoundFlowView(String service, String rule, int exchanges) {
   }

   /**
    * A flow no rule binds: its service, the host of its first exchange, its
    * exchanges, and the API a line of the team's {@code mappings.yaml} names for
    * it when that API is not one the team may bind to ({@code Shop API 1.0}).
    */
   public record UnmatchedFlowView(String service, Optional<String> host, int exchanges, Optional<String> unknownApi) {
   }
}
