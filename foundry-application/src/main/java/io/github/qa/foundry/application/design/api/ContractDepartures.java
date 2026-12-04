package io.github.qa.foundry.application.design.api;

import java.util.List;

/**
 * Published language: what one API's contract departs from in its traffic
 * (E2.10, E2.13): the contract, by its source and artifact, the team's update
 * mode, each divergence that departs with the values it names, and, in the
 * {@code add-new} mode, each operation its traffic uses and it does not
 * document.
 */
public record ContractDepartures(String source, String artifact, String update, List<DepartureView> departures,
      List<AdditionView> additions) {
   public ContractDepartures {
      departures = List.copyOf(departures);
      additions = List.copyOf(additions);
   }

   /**
    * One divergence that departs from the contract: its operation, part, location,
    * field and rule, and the values it names, as JSON.
    */
   public record DepartureView(String operation, String part, String location, String field, String rule,
         List<String> values) {
      public DepartureView {
         values = List.copyOf(values);
      }
   }

   /**
    * One operation the traffic uses and the contract does not document: its
    * method, the pattern of its path, its path parameters and the status most of
    * its calls got.
    */
   public record AdditionView(String method, String pattern, List<String> parameters, String response) {
      public AdditionView {
         parameters = List.copyOf(parameters);
      }
   }
}
