package io.github.qa.foundry.application.teamcontext.api;

import java.util.List;

/**
 * Published read model: the links a team space declares (E3.4), in file order.
 * Evolution rule: additions only.
 */
public record TeamLinks(List<TeamLinkView> links) {
   public TeamLinks {
      links = List.copyOf(links);
   }

   /**
    * One declared link: the operation whose response gives the value
    * ({@code POST /orders/{orderId}/payments}), the operation it leads to
    * ({@code GET /payments/{paymentId}}) and the value of each parameter.
    */
   public record TeamLinkView(String operation, String target, List<ParameterView> parameters) {
      public TeamLinkView {
         parameters = List.copyOf(parameters);
      }
   }

   /**
    * A parameter of the target and its runtime expression
    * ({@code $response.body#/paymentId}).
    */
   public record ParameterView(String name, String expression) {
   }
}
