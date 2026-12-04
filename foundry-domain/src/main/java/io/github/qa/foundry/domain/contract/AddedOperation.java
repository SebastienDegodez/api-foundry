package io.github.qa.foundry.domain.contract;

import java.util.List;

/**
 * What an operation added to a contract declares (E2.13): its path parameters,
 * each a required {@code string}, and its one response.
 */
public record AddedOperation(List<String> parameters, AddedResponse response) {
   public AddedOperation {
      parameters = List.copyOf(parameters);
   }
}
