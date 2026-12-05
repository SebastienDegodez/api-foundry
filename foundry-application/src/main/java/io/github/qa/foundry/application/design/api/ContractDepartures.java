package io.github.qa.foundry.application.design.api;

import java.util.List;

/**
 * Published language: what one API's contract departs from in its traffic
 * (E2.10, E2.13): the contract, by its source and artifact, the team's update
 * mode, each divergence that departs with the values it names, and, in the
 * {@code add-new} mode, each operation its traffic uses and it does not
 * document, and those left out because their path pattern is only proposed.
 */
public record ContractDepartures(String source, String artifact, String update, List<DepartureView> departures,
      Additions additions) {
   /**
    * The operations an {@code add-new} update adds, and those it leaves out until
    * a person confirms or corrects their path pattern (E2.12).
    */
   public record Additions(List<AdditionView> added, List<AdditionView> awaitingPattern) {
      public Additions {
         added = List.copyOf(added);
         awaitingPattern = List.copyOf(awaitingPattern);
      }

      public static Additions none() {
         return new Additions(List.of(), List.of());
      }
   }

   public ContractDepartures {
      departures = List.copyOf(departures);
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
