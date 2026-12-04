package io.github.qa.foundry.application.contract.api;

import java.util.List;

/**
 * Published language: a link to add under the {@code links} of the response of
 * that status of the operation ({@code POST /orders}, {@code 201}), named
 * {@code name}, leading to the operation whose {@code operationId} is
 * {@code targetId}, its parameters and how many observed calls it is deduced
 * from (E3.7).
 */
public record ProposedLinkView(String operation, String status, String name, String targetId,
      List<ParameterView> parameters, int calls) {
   public ProposedLinkView {
      parameters = List.copyOf(parameters);
   }

   /** A parameter of the target and its runtime expression. */
   public record ParameterView(String name, String expression) {
   }
}
